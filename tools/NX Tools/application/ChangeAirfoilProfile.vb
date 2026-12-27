' NX 2306. Change the embedded coordinates of an existing airfoil.
' Runs from Tools > Journal > Play. A successful edit is one NX Undo step.
Option Strict Off
Option Explicit On
Option Infer On
Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Reflection
Imports System.Security.Cryptography
Imports System.Windows.Forms
Imports NXOpen
Imports NXOpen.Features
Imports NXOpen.UF

Module ChangeAirfoilProfile
    Private Const Title As String = "Change Airfoil Profile"
    Private Const SourceAttribute As String = "Airfoil profile source"
    Private Const RuleAttribute As String = "Airfoil rule instance"

    Public Sub Main()
        Dim session As NXOpen.Session = NXOpen.Session.GetSession()
        Try
            Dim part = session.Parts.Work
            If part Is Nothing Then Throw New InvalidOperationException("Open the part containing the embedded airfoil.")
            Dim features As New List(Of Feature)
            For Each feature As Feature In part.Features
                If feature.HasUserAttribute(SourceAttribute, NXObject.AttributeType.String, -1) Then features.Add(feature)
            Next
            If features.Count = 0 Then Throw New InvalidOperationException("This part has no airfoil with an embedded profile source.")
            Dim target = features(0)
            If features.Count > 1 Then
                Dim names As New List(Of String)
                For i As Integer = 0 To features.Count - 1
                    names.Add((i+1).ToString() & ". " & features(i).Name & "   " & features(i).JournalIdentifier)
                Next
                Dim choice = Microsoft.VisualBasic.Interaction.InputBox(String.Join(vbCrLf,names.ToArray()) & vbCrLf & "Enter the airfoil number.",Title,"1")
                If choice.Trim() = "" Then Return
                Dim index As Integer
                If Not Integer.TryParse(choice,index) OrElse index < 1 OrElse index > features.Count Then Throw New ArgumentException("Choose a number shown in the list.")
                target = features(index-1)
            End If
            Dim instance As Object = FindRule(session,part,target,features.Count)
            Dim source As String = Nothing
            Dim data As Byte() = ChooseProfile(session,part,source)
            If data Is Nothing Then Return
            ApplyProfile(session,part,target,instance,data,source)
            UI.GetUI().NXMessageBox.Show(Title,NXMessageBox.DialogType.Information,"Updated " & target.JournalIdentifier & " from " & source & "." & vbCrLf & "Save the part to share the new profile.")
        Catch ex As Exception
            UI.GetUI().NXMessageBox.Show(Title,NXMessageBox.DialogType.Error,ex.GetBaseException().Message)
        End Try
    End Sub

    Private Function FindRule(session As Session,part As Part,target As Feature,featureCount As Integer) As Object
        Dim manager As Object = RuleManager(session)
        Dim collection As Object = manager.RuleInstanceCollection
        Dim args As Object() = {part,Nothing}
        collection.GetType().GetMethod("GetRules").Invoke(collection,args)
        Dim id As String = Nothing
        If target.HasUserAttribute(RuleAttribute,NXObject.AttributeType.String,-1) Then id=target.GetStringUserAttribute(RuleAttribute,-1)
        Dim matches As New List(Of Object)
        For Each candidate As Object In CType(args(1),Array)
            If id IsNot Nothing AndAlso CStr(candidate.JournalIdentifier) <> id Then Continue For
            Dim x As Object=Nothing, y As Object=Nothing
            FindCoordinateNodes(candidate,x,y)
            If x IsNot Nothing AndAlso y IsNot Nothing Then matches.Add(candidate)
        Next
        If matches.Count<>1 OrElse (id Is Nothing AndAlso featureCount<>1) Then Throw New InvalidOperationException("NX could not uniquely associate the selected feature with its embedded X and Y inputs.")
        Return matches(0)
    End Function

    Private Function RuleManager(s As Session) As Object
        Const typeName As String = "NXOpen.Rule.RuleManager"
        Dim ruleType As Type = Nothing
        For Each loadedAssembly As Assembly In AppDomain.CurrentDomain.GetAssemblies()
            Dim name = loadedAssembly.GetName().Name
            If String.Equals(name, "RuleOpen", StringComparison.OrdinalIgnoreCase) OrElse name.StartsWith("NXOpen", StringComparison.OrdinalIgnoreCase) Then
                ruleType = loadedAssembly.GetType(typeName, False)
                If ruleType IsNot Nothing Then Exit For
            End If
        Next
        If ruleType Is Nothing Then
            ' On .NET Framework, CodeBase identifies the original NXOpen.dll when
            ' the journal host loads each assembly into a different cache folder.
            Dim executable As String
            Using host = System.Diagnostics.Process.GetCurrentProcess()
                executable = host.MainModule.FileName
            End Using
            Dim paths = RuleAssemblyPaths(GetType(Session).Assembly.CodeBase, Environment.GetEnvironmentVariable("UGII_BASE_DIR"), executable)
            For Each filename In paths
                If File.Exists(filename) Then
                    ruleType = Assembly.LoadFrom(filename).GetType(typeName, True)
                    Exit For
                End If
            Next
            If ruleType Is Nothing Then Throw New FileNotFoundException("RuleOpen.dll was absent from the running NX installation paths checked:" & vbCrLf & String.Join(vbCrLf, paths.ToArray()))
        End If
        Dim factory = ruleType.GetMethod("GetRuleManager", New Type(){GetType(Session)})
        If factory Is Nothing Then Throw New MissingMethodException(ruleType.FullName, "GetRuleManager(Session)")
        Return factory.Invoke(Nothing, New Object(){s})
    End Function

    Private Function RuleAssemblyPaths(codeBase As String, installRoot As String, executable As String) As List(Of String)
        Dim folders As New List(Of String)
        Dim original As Uri = Nothing
        If Uri.TryCreate(codeBase, UriKind.Absolute, original) AndAlso original.IsFile Then
            folders.Add(Path.GetDirectoryName(original.LocalPath))
        End If
        If Not String.IsNullOrWhiteSpace(installRoot) Then
            Dim bin = Path.Combine(installRoot.Trim().Trim(""""c), "NXBIN")
            folders.Add(Path.Combine(bin, "managed"))
            folders.Add(bin)
        End If
        If String.Equals(Path.GetFileName(executable), "ugraf.exe", StringComparison.OrdinalIgnoreCase) Then
            Dim bin = Path.GetDirectoryName(executable)
            folders.Add(Path.Combine(bin, "managed"))
            folders.Add(bin)
        End If
        Dim paths As New List(Of String)
        For Each folder In folders
            Dim filename = Path.GetFullPath(Path.Combine(folder, "RuleOpen.dll"))
            If Not paths.Exists(Function(existing) String.Equals(existing, filename, StringComparison.OrdinalIgnoreCase)) Then paths.Add(filename)
        Next
        Return paths
    End Function

    Private Sub FindCoordinateNodes(instance As Object,ByRef xNode As Object,ByRef yNode As Object)
        For Each node As Object In instance.RuleObject.RuleNodeCollection
            If CStr(node.NodeIdentifier) <> "Input - NumberList" Then Continue For
            Dim label = CStr(node.JournalIdentifier)
            If label.StartsWith("X (",StringComparison.Ordinal) OrElse label.StartsWith("Normalized X coordinates (",StringComparison.Ordinal) Then xNode=node
            If label.StartsWith("Y (",StringComparison.Ordinal) OrElse label.StartsWith("Normalized Y coordinates (",StringComparison.Ordinal) Then yNode=node
        Next
    End Sub

    Private Function ChooseProfile(session As Session,part As Part,ByRef source As String) As Byte()
        Dim managed As Boolean
        UFSession.GetUFSession().UF.IsUgmanagerActive(managed)
        If managed Then
            Dim choice=MessageBox.Show("Read a Text dataset from the current Teamcenter revision?" & vbCrLf & "Yes opens Teamcenter. No opens a CSV or DAT on disk.",Title,MessageBoxButtons.YesNoCancel)
            If choice=DialogResult.Cancel Then Return Nothing
            If choice=DialogResult.Yes Then
                Dim name=Microsoft.VisualBasic.Interaction.InputBox("Name of the Text dataset attached under Specifications on " & part.FullPath,Title).Trim()
                If name="" Then Return Nothing
                Return ReadDataset(session,part,name,source)
            End If
        End If
        Using picker As New OpenFileDialog()
            picker.Title="Select a normalized airfoil CSV or DAT"
            picker.Filter="Airfoil coordinates (*.csv, *.dat)|*.csv;*.dat"
            If picker.ShowDialog()<>DialogResult.OK Then Return Nothing
            source=Path.GetFileName(picker.FileName)
            Return File.ReadAllBytes(picker.FileName)
        End Using
    End Function

    Private Function ReadDataset(session As Session,part As Part,name As String,ByRef source As String) As Byte()
        Dim fm=session.PdmSession.NewFileManagement()
        Dim counts As Integer()=Nothing, files As PDM.PdmFile()=Nothing
        Dim result=fm.GetAttachedFiles(New NXObject(){part},New String(){"IMAN_specification"},New String(){"Text"},New String(){name},New String(){"Text"},New String(){""},New String(){""},"",counts,files)
        If result.Length<>1 OrElse result(0)<>0 OrElse files Is Nothing OrElse files.Length<>1 Then Throw New IOException("Expected one Text named reference on dataset " & name & " under " & part.FullPath & ".")
        Dim filename=files(0).GetFileName()
        If Not IsDatFile(filename) AndAlso Not filename.EndsWith(".csv",StringComparison.OrdinalIgnoreCase) Then Throw New IOException("Expected a .csv or .dat file on dataset " & name & ". Found " & filename & ".")
        Dim folder=Path.Combine(Path.GetTempPath(),"NXAirfoil-" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim exported As String()=Nothing
            fm.ExportNamedReferences(part.GetStringUserAttribute("DB_PART_NO",-1),part.GetStringUserAttribute("DB_PART_REV",-1),name,"Text","IMAN_specification","Text",folder,exported)
            Dim paths=Directory.GetFiles(folder,"*",SearchOption.AllDirectories)
            If paths.Length<>1 Then Throw New IOException("NX did not download exactly one file from " & name & ".")
            source=part.FullPath & " / " & name & " / " & filename
            Return File.ReadAllBytes(paths(0))
        Finally
            Directory.Delete(folder,True)
        End Try
    End Function

    Private Function IsDatFile(source As String) As Boolean
        Return source.EndsWith(".dat", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Function ReadNumber(field As String, isDat As Boolean, ByRef value As Double) As Boolean
        If isDat Then field = field.Replace("D","E").Replace("d","e")
        Return Double.TryParse(field, NumberStyles.Float, CultureInfo.InvariantCulture, value) AndAlso Not Double.IsNaN(value) AndAlso Not Double.IsInfinity(value)
    End Function

    Private Sub ParseProfile(source As String, data As Byte(), xs As List(Of Double), ys As List(Of Double))
        Dim isDat = IsDatFile(source)
        If Not isDat AndAlso Not source.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) Then Throw New FormatException("Choose an airfoil .csv or .dat file.")
        Dim coords As New List(Of Double())
        Using reader As New StreamReader(New MemoryStream(data), System.Text.Encoding.UTF8, True)
            Dim row As Integer = 0
            If Not isDat Then
                Dim header = reader.ReadLine()
                row = 1
                If header Is Nothing OrElse Not String.Equals(header.Replace(" ","").Trim(), "X,Y", StringComparison.OrdinalIgnoreCase) Then Throw New FormatException("Use a normalized CSV with an X,Y header and points in perimeter order.")
            End If
            Dim firstDatLine = isDat
            While Not reader.EndOfStream
                row += 1
                Dim line = reader.ReadLine()
                If isDat Then line = line.Split("#"c)(0).Trim()
                If String.IsNullOrWhiteSpace(line) Then Continue While
                Dim fields = If(isDat, System.Text.RegularExpressions.Regex.Split(line, "\s+"), line.Split(","c))
                Dim x, y As Double
                If firstDatLine Then
                    firstDatLine = False
                    ' A DAT can start with a profile designation, including a numeric NACA number.
                    If fields.Length = 1 AndAlso System.Text.RegularExpressions.Regex.IsMatch(fields(0), "^[0-9]{3,}$") Then Continue While
                    Dim test As Double
                    If Not Double.TryParse(fields(0).Replace("D","E").Replace("d","e"), NumberStyles.Float, CultureInfo.InvariantCulture, test) AndAlso System.Text.RegularExpressions.Regex.IsMatch(line, "[A-Za-z]") AndAlso Not line.Contains(",") Then Continue While
                End If
                Dim columns = fields.Length
                If Not (columns = 2 OrElse (isDat AndAlso columns = 3)) OrElse Not ReadNumber(fields(0),isDat,x) OrElse Not ReadNumber(fields(1),isDat,y) Then Throw New FormatException("Expected two finite coordinates (or X Y 0 in a DAT) on line " & row.ToString() & ".")
                If columns = 3 Then
                    Dim z As Double
                    If Not ReadNumber(fields(2),isDat,z) OrElse z <> 0 Then Throw New FormatException("Expected a planar profile (third column 0) on line " & row.ToString() & ".")
                End If
                coords.Add(New Double(){x,y})
            End While
        End Using

        ' Counted DAT files store upper and lower surfaces separately, both nose first.
        If isDat AndAlso coords.Count > 0 Then
            Dim counts = coords(0)
            If counts(0) >= 2 AndAlso counts(1) >= 2 AndAlso Math.Truncate(counts(0)) = counts(0) AndAlso Math.Truncate(counts(1)) = counts(1) Then
                If counts(0) + counts(1) <> coords.Count - 1 Then Throw New FormatException("The Lednicer surface counts do not match the number of coordinate rows.")
                coords.RemoveAt(0)
                coords.Reverse(0,CInt(counts(0)))
            End If
        End If
        Dim distinct As New Dictionary(Of String,Boolean)(StringComparer.Ordinal)
        For Each xy As Double() In coords
            If xs.Count > 0 AndAlso xs(xs.Count-1) = xy(0) AndAlso ys(ys.Count-1) = xy(1) Then Continue For
            xs.Add(xy(0))
            ys.Add(xy(1))
            distinct(xy(0).ToString("R",CultureInfo.InvariantCulture) & "," & xy(1).ToString("R",CultureInfo.InvariantCulture)) = True
        Next
        If distinct.Count < 4 Then Throw New FormatException("A cubic airfoil needs at least four distinct points.")
    End Sub

    Private Sub ApplyProfile(session As Session,part As Part,target As Feature,instance As Object,data As Byte(),source As String)
        Dim xs As New List(Of Double), ys As New List(Of Double)
        ParseProfile(source,data,xs,ys)
        Dim xNode As Object=Nothing, yNode As Object=Nothing
        FindCoordinateNodes(instance,xNode,yNode)
        Dim children=target.GetChildren()
        Dim mark=session.SetUndoMark(Session.MarkVisibility.Visible,Title)
        Try
            Dim edit=part.Features.StartEditWithRollbackManager(target,mark)
            Try
                Dim builder=part.Features.CreateAlgorithmicFeatureBuilder(target)
                Try
                    instance.CreateDoubleNodeOutput(xNode,xs.ToArray())
                    instance.CreateDoubleNodeOutput(yNode,ys.ToArray())
                    builder.CommitFeature()
                Finally
                    builder.Destroy()
                End Try
                edit.UpdateFeature(False)
            Finally
                Try
                    edit.Stop()
                Finally
                    edit.Destroy()
                End Try
            End Try
            If session.UpdateManager.DoUpdate(mark)<>0 Then Throw New InvalidOperationException("NX reported an error updating the model.")
            Dim errors As New List(Of String)(target.GetFeatureErrorMessages())
            For Each child As Feature In children
                errors.AddRange(child.GetFeatureErrorMessages())
            Next
            If errors.Count<>0 Then Throw New InvalidOperationException(String.Join(vbCrLf,errors.ToArray()))
            Dim entities=target.GetEntities()
            If entities.Length<>1 OrElse Not TypeOf entities(0) Is Spline Then Throw New InvalidOperationException("The edited section did not produce a spline.")
            Using hash=SHA256.Create()
                Dim digest=BitConverter.ToString(hash.ComputeHash(data)).Replace("-","")
                target.SetUserAttribute("Airfoil source SHA256",-1,digest,Update.Option.Now)
            End Using
            target.SetUserAttribute(SourceAttribute,-1,source,Update.Option.Now)
            target.SetUserAttribute(RuleAttribute,-1,CStr(instance.JournalIdentifier),Update.Option.Now)
        Catch
            session.UndoToMark(mark,Nothing)
            session.DeleteUndoMark(mark,Nothing)
            Throw
        End Try
    End Sub
    Public Function GetUnloadOption(dummy As String) As Integer
        Return CInt(Session.LibraryUnloadOption.Immediately)
    End Function
End Module
