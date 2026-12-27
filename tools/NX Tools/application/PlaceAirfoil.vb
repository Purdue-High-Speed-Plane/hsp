' Place Airfoil (Block UI Styler dialog). v8.2.
' Needs PlaceAirfoilDlg.dlx next to this file's folder (HSP_NX\application) or in UGII_USER_DIR\application.
Option Strict Off
Option Explicit On
Option Infer On
Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Reflection
Imports NXOpen
Imports NXOpen.BlockStyler
Imports NXOpen.Features

Public Class PlaceAirfoilDlg
    Private Shared theSession As Session
    Private Shared theUI As UI
    Private theDlxFileName As String
    Private theDialog As NXOpen.BlockStyler.BlockDialog
    Private fileSel As NXOpen.BlockStyler.FileSelection
    Private chordText As NXOpen.BlockStyler.LinearDimension
    Private stationSel As NXOpen.BlockStyler.SelectFeature

    Public Sub New()
        theSession = Session.GetSession()
        theUI = UI.GetUI()
        theDlxFileName = FindDlx("PlaceAirfoilDlg.dlx")
        theDialog = theUI.CreateDialog(theDlxFileName)
        theDialog.AddApplyHandler(AddressOf apply_cb)
        theDialog.AddOkHandler(AddressOf ok_cb)
        theDialog.AddUpdateHandler(AddressOf update_cb)
        theDialog.AddInitializeHandler(AddressOf initialize_cb)
        theDialog.AddDialogShownHandler(AddressOf dialogShown_cb)
    End Sub

    Private Shared Function FindDlx(name As String) As String
        Dim tried As New List(Of String)
        Dim dirs As New List(Of String)
        Dim userDir As String = Environment.GetEnvironmentVariable("UGII_USER_DIR")
        If Not String.IsNullOrWhiteSpace(userDir) Then
            For Each d In userDir.Split(";"c)
                If d.Trim().Length > 0 Then
                    dirs.Add(Path.Combine(d.Trim().Trim(""""c), "application"))
                    dirs.Add(d.Trim().Trim(""""c))
                End If
            Next
        End If
        Try
            dirs.Add(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location))
        Catch
        End Try
        dirs.Add(Directory.GetCurrentDirectory())
        For Each d In dirs
            Try
                Dim full = Path.Combine(d, name)
                tried.Add(full)
                If File.Exists(full) Then Return full
            Catch
            End Try
        Next
        Session.GetSession().ListingWindow.Open()
        Session.GetSession().ListingWindow.WriteLine("PlaceAirfoilDlg.dlx not found. Looked in:" & vbCrLf & String.Join(vbCrLf, tried.ToArray()))
        Return name
    End Function

    Public Shared Sub Main()
        Dim dlg As PlaceAirfoilDlg = Nothing
        Try
            If Session.GetSession().Parts.Work Is Nothing Then
                UI.GetUI().NXMessageBox.Show("Place Airfoil", NXMessageBox.DialogType.Error, "Open the Modeling part that will contain the section.")
                Return
            End If
            dlg = New PlaceAirfoilDlg()
            dlg.Launch()
        Catch ex As Exception
            UI.GetUI().NXMessageBox.Show("Place Airfoil", NXMessageBox.DialogType.Error, ex.GetBaseException().Message)
        Finally
            If dlg IsNot Nothing Then dlg.Dispose()
        End Try
    End Sub

    Public Shared Function GetUnloadOption(ByVal arg As String) As Integer
        Return CType(Session.LibraryUnloadOption.Immediately, Integer)
    End Function

    Public Function Launch() As NXOpen.BlockStyler.BlockDialog.DialogResponse
        Return theDialog.Launch()
    End Function

    Public Sub Dispose()
        If theDialog IsNot Nothing Then
            theDialog.Dispose()
            theDialog = Nothing
        End If
    End Sub

    Public Sub initialize_cb()
        Try
            fileSel = CType(theDialog.TopBlock.FindBlock("fileSel"), NXOpen.BlockStyler.FileSelection)
            chordText = CType(theDialog.TopBlock.FindBlock("chordText"), NXOpen.BlockStyler.LinearDimension)
            stationSel = CType(theDialog.TopBlock.FindBlock("stationSel"), NXOpen.BlockStyler.SelectFeature)
        Catch ex As Exception
            theUI.NXMessageBox.Show("Place Airfoil", NXMessageBox.DialogType.Error, ex.ToString)
        End Try
    End Sub

    Public Sub dialogShown_cb()
        Try
            Dim o As Object = chordText
            Try : o.Formula = "10" : Catch : End Try
            Try : o.Value = 10.0 : Catch : End Try
        Catch ex As Exception
        End Try
    End Sub

    Public Function update_cb(ByVal block As NXOpen.BlockStyler.UIBlock) As Integer
        Return 0
    End Function

    Public Function apply_cb() As Integer
        DoPlace()
        Return 0
    End Function

    Public Function ok_cb() As Integer
        DoPlace()
        Return 0
    End Function

    ' Returns True if an airfoil was placed.
    Private Function DoPlace() As Boolean
        Dim s As Session = Session.GetSession()
        Try
            Dim part As Part = s.Parts.Work
            If part Is Nothing Then Throw New InvalidOperationException("Open the Modeling part that will contain the section.")
            Dim source As String = CStr(Prop(fileSel, "Path"))
            If String.IsNullOrWhiteSpace(source) Then Throw New InvalidOperationException("Select an airfoil file (.dat, .csv or .txt).")
            source = source.Trim().Trim(""""c)
            Dim ext = Path.GetExtension(source).ToLowerInvariant()
            If ext <> ".dat" AndAlso ext <> ".csv" AndAlso ext <> ".txt" Then Throw New InvalidOperationException("The airfoil file must be .dat, .csv or .txt.")
            If Not File.Exists(source) Then Throw New FileNotFoundException("File not found: " & source)

            Dim entry As String = CStr(Prop(chordText, "Formula"))
            If String.IsNullOrWhiteSpace(entry) Then entry = CStr(Prop(chordText, "Value"))

            Dim frame As CartesianCoordinateSystem = ResolveCsys()
            Return AirfoilCore.Place(s, part, source, entry.Trim(), frame)
        Catch ex As Exception
            s.ListingWindow.Open()
            s.ListingWindow.WriteLine("Place Airfoil failed: " & ex.GetBaseException().Message)
            theUI.NXMessageBox.Show("Place Airfoil", NXMessageBox.DialogType.Error, ex.GetBaseException().Message)
            Return False
        End Try
    End Function

    Private Shared Function Prop(o As Object, name As String) As Object
        Try
            Return CallByName(o, name, CallType.Get)
        Catch
            Return Nothing
        End Try
    End Function

    Private Function ResolveCsys() As CartesianCoordinateSystem
        Dim picked As TaggedObject() = stationSel.GetSelectedObjects()
        If picked Is Nothing OrElse picked.Length = 0 Then Throw New InvalidOperationException("Select the station CSYS feature.")
        Dim seen As New List(Of String)
        For Each item In picked
            Dim direct = TryCast(item, CartesianCoordinateSystem)
            If direct IsNot Nothing Then Return direct
            Dim feat = TryCast(item, Feature)
            If feat IsNot Nothing Then
                For Each e In feat.GetEntities()
                    Dim c = TryCast(e, CartesianCoordinateSystem)
                    If c IsNot Nothing Then Return c
                    seen.Add(e.GetType().Name)
                Next
            Else
                seen.Add(item.GetType().Name)
            End If
        Next
        Throw New InvalidOperationException("The selected feature does not contain a coordinate system (found: " & String.Join(", ", seen.ToArray()) & "). Pick a Datum CSYS feature.")
    End Function
End Class

Public Module AirfoilCore
    ' True = after each placement, the Information window lists the node types NX accepted. Set False once the names are recorded.
    Public Const LogNodeNames As Boolean = False

    ' Checks the airfoil file before anything is built. Errors stop the placement; warnings are shown and the placement continues.
    Private Sub CheckProfile(profile As List(Of Double()), chord As Double, s As Session)
        Dim minX As Double = Double.MaxValue, maxX As Double = Double.MinValue
        For Each xy In profile
            If xy(0) < minX Then minX = xy(0)
            If xy(0) > maxX Then maxX = xy(0)
        Next
        If Math.Abs(minX) > 0.002 OrElse Math.Abs(maxX - 1.0) > 0.002 Then
            Throw New FormatException("The airfoil file is not normalized to a chord of 1: its x values run from " & minX.ToString("0.0000", CultureInfo.InvariantCulture) & " to " & maxX.ToString("0.0000", CultureInfo.InvariantCulture) & " (expected 0 to 1). The chord would come out wrong, so nothing was placed. Use a file with the leading edge at x = 0 and the trailing edge at x = 1.")
        End If
        Dim warnings As New List(Of String)
        Dim first = profile(0), last = profile(profile.Count - 1)
        If first(0) < 0.9 OrElse last(0) < 0.9 Then
            warnings.Add("The file does not start and end at the trailing edge (Selig order). The spline may not follow the airfoil correctly.")
        End If
        Dim gap As Double = Math.Sqrt((first(0) - last(0)) ^ 2 + (first(1) - last(1)) ^ 2) * chord
        If gap > 0.001 Then
            warnings.Add("The trailing edge is open by " & gap.ToString("0.000", CultureInfo.InvariantCulture) & " mm at this chord. This tool does not close it; add the closing line yourself.")
        End If
        If profile.Count < 30 Then
            warnings.Add("Only " & CStr(profile.Count) & " points: the shape may be coarse. 50 or more is better.")
        End If
        If warnings.Count > 0 Then
            Dim text As String = String.Join(vbCrLf & vbCrLf, warnings.ToArray())
            s.ListingWindow.Open()
            s.ListingWindow.WriteLine("Place Airfoil warnings:" & vbCrLf & text)
            UI.GetUI().NXMessageBox.Show("Place Airfoil", NXMessageBox.DialogType.Warning, text)
        End If
    End Sub

    Public Function Place(s As Session, part As Part, source As String, entry As String, frame As CartesianCoordinateSystem) As Boolean
        Dim chord As Double
        Dim chordExpr As Object = Nothing
        If Not Double.TryParse(entry, NumberStyles.Float, CultureInfo.CurrentCulture, chord) AndAlso Not Double.TryParse(entry, NumberStyles.Float, CultureInfo.InvariantCulture, chord) Then
            Try
                chordExpr = part.Expressions.FindObject(entry)
            Catch
                chordExpr = Nothing
            End Try
            If chordExpr Is Nothing Then Throw New FormatException("Chord: enter a number, or the exact name of an expression in this part (for example VT_Root_Chord).")
            chord = CDbl(chordExpr.Value)
        End If
        If chord <= 0 OrElse Double.IsInfinity(chord) OrElse Double.IsNaN(chord) Then Throw New FormatException("Chord length must be positive and finite.")
        Dim data = File.ReadAllBytes(source)
        Dim profile = ProfileCoordinates(source, data)
        CheckProfile(profile, chord, s)
        Dim log As New QuietLog()
        Dim mark = s.SetUndoMark(Session.MarkVisibility.Visible, "Place Airfoil Section")
        Try
            Dim manager As Object = RuleManager(s)
            Dim instance As Object = BuildInEditor(s, part, manager, profile, chord, chordExpr, frame, NextRuleName(manager, part), log)
            Dim section = Commit(part, instance)
            If LogNodeNames Then log.DumpAccepted(s)
            Dim errors = section.GetFeatureErrorMessages()
            If errors.Length > 0 Then Throw New InvalidOperationException(String.Join(vbCrLf, errors))
            Dim entities = section.GetEntities()
            If entities.Length <> 1 OrElse Not TypeOf entities(0) Is Spline Then Throw New InvalidOperationException("NX could not create a spline from this perimeter. Check point order and duplicate rows.")
            section.SetName("Airfoil " & Path.GetFileNameWithoutExtension(source))
            section.SetUserAttribute("Airfoil profile source", -1, Path.GetFileName(source), Update.Option.Now)
            If chordExpr IsNot Nothing Then section.SetUserAttribute("Airfoil chord expression", -1, CStr(chordExpr.Name), Update.Option.Now)
            section.SetUserAttribute("Airfoil rule instance", -1, CStr(instance.JournalIdentifier), Update.Option.Now)
            Using hash = System.Security.Cryptography.SHA256.Create()
                section.SetUserAttribute("Airfoil source SHA256", -1, BitConverter.ToString(hash.ComputeHash(data)).Replace("-", ""), Update.Option.Now)
            End Using
            Return True
        Catch buildError As Exception
            s.UndoToMark(mark, Nothing)
            s.DeleteUndoMark(mark, Nothing)
            log.Dump(s)
            s.ListingWindow.WriteLine("Algorithmic placement failed: " & buildError.GetBaseException().Message)
            Throw New InvalidOperationException("Algorithmic placement failed: " & buildError.GetBaseException().Message & vbCrLf & "Copy the Information window text and send it for debugging.")
        End Try
    End Function

    Public Function ProfileCoordinates(source As String, data As Byte()) As List(Of Double())
        Dim inputRows As New List(Of String)
        Using reader As New StreamReader(New MemoryStream(data), System.Text.Encoding.UTF8, True)
            While Not reader.EndOfStream
                inputRows.Add(reader.ReadLine())
            End While
        End Using
        Dim rows = inputRows.ToArray()
        Dim standard = Path.GetExtension(source).Equals(".csv", StringComparison.OrdinalIgnoreCase) AndAlso rows.Length > 0 AndAlso rows(0).Trim().Equals("X,Y", StringComparison.OrdinalIgnoreCase)
        Dim coords As New List(Of Double())
        Dim titleSeen As Boolean = False
        For i As Integer = 0 To rows.Length-1
            If standard AndAlso i=0 Then Continue For
            Dim one = rows(i).Split("#"c)(0).Trim()
            If one.Length = 0 Then
                Continue For
            End If
            Dim fields = If(one.Contains(","),one.Split(","c),System.Text.RegularExpressions.Regex.Split(one,"\s+"))
            If standard AndAlso fields.Length <> 2 Then Throw New FormatException("Expected exactly two columns on CSV line " & CStr(i+1) & ".")
            Dim nums(2) As Double
            Dim valid = fields.Length = 2 OrElse fields.Length = 3
            If valid Then
                For j As Integer = 0 To fields.Length-1
                    If Not Double.TryParse(fields(j).Replace("D","E").Replace("d","e"), NumberStyles.Float, CultureInfo.InvariantCulture, nums(j)) OrElse Double.IsNaN(nums(j)) OrElse Double.IsInfinity(nums(j)) Then valid = False
                Next
            End If
            If Not valid Then
                Dim first As Double
                If coords.Count = 0 AndAlso Not titleSeen AndAlso Not Double.TryParse(fields(0), NumberStyles.Float, CultureInfo.InvariantCulture, first) AndAlso System.Text.RegularExpressions.Regex.IsMatch(one,"[A-Za-z]") Then
                    titleSeen = True
                    Continue For
                End If
                Throw New FormatException("Invalid coordinates on line " & CStr(i+1) & ".")
            End If
            If nums(2) <> 0 Then Throw New FormatException("Expected planar coordinates on line " & CStr(i+1) & ".")
            coords.Add(nums)
        Next
        If coords.Count < 4 Then Throw New FormatException("A cubic profile needs at least four distinct points.")
        Dim counts = coords(0)
        If Not standard AndAlso counts(0)>=2 AndAlso counts(1)>=2 AndAlso counts(0)=Math.Truncate(counts(0)) AndAlso counts(1)=Math.Truncate(counts(1)) Then
            If counts(0)+counts(1) <> coords.Count-1 Then Throw New FormatException("The Lednicer point counts disagree with the file.")
            coords.RemoveAt(0)
            coords.Reverse(0,CInt(counts(0)))
        End If
        Dim perimeter As New List(Of Double())
        For Each xy In coords
            If perimeter.Count = 0 OrElse xy(0) <> perimeter(perimeter.Count-1)(0) OrElse xy(1) <> perimeter(perimeter.Count-1)(1) Then perimeter.Add(xy)
        Next
        If perimeter.Count < 4 Then Throw New FormatException("A cubic profile needs at least four distinct points.")
        Return perimeter
    End Function

    Public Function NextRuleName(manager As Object, part As Part) As String
        Dim collection As Object = manager.RuleInstanceCollection
        Dim args As Object() = {part, Nothing}
        collection.GetType().GetMethod("GetRules").Invoke(collection, args)
        Dim used As New Dictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)
        Dim rules = TryCast(args(1), Array)
        If rules IsNot Nothing Then
            For Each instance As Object In rules
                used(CStr(instance.RuleObject.RuleName)) = True
            Next
        End If
        Dim name As String = "Airfoil Section Embedded"
        Dim counter As Integer = 1
        While used.ContainsKey(name)
            counter += 1
            name = "Airfoil Section Embedded " & counter.ToString(CultureInfo.InvariantCulture)
        End While
        Return name
    End Function

    Public Function RuleManager(s As Session) As Object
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

    Public Function Commit(part As Part, instance As Object) As Feature
        Dim features As Object = part.Features
        Dim existing As New List(Of Tag)
        For Each item As Feature In part.Features
            existing.Add(item.Tag)
        Next
        Dim builder As Object = features.CreateAlgorithmicFeatureBuilder(Nothing)
        Try
            builder.RuleInstance = instance
            builder.IsAssociative = True
            Dim created = CType(builder.CommitFeature(), Feature)
            If created Is Nothing Then
                For Each item As Feature In part.Features
                    If existing.Contains(item.Tag) Then Continue For
                    If created IsNot Nothing Then Throw New InvalidOperationException("NX created more than one algorithmic feature.")
                    created = item
                Next
            End If
            If created Is Nothing Then Throw New InvalidOperationException("NX did not return the new algorithmic feature.")
            Return created
        Finally
            builder.Destroy()
        End Try
    End Function

    Public Function BuildInEditor(s As Session, part As Part, manager As Object, profile As List(Of Double()), chord As Double, chordExpr As Object, frame As CartesianCoordinateSystem, ruleName As String, log As QuietLog) As Object
        Dim editorType = manager.GetType().Assembly.GetType("NXOpen.Rule.LogicEditorManager", True)
        Dim logic As Object = editorType.GetMethod("GetLogicEditorManager").Invoke(Nothing, New Object(){s})
        Dim sessionApi As Object = s
        Dim partApi As Object = part
        log.WriteLine("Place Airfoil v8.2. UGII_BASE_DIR = " & Environment.GetEnvironmentVariable("UGII_BASE_DIR"))
        sessionApi.BeginTaskEnvironment()
        Try
            logic.Initialize("AM")
            Dim instance As Object
            Dim root As Object
            Try
                Dim builder As Object = partApi.DiagrammingManager.Sheets.CreateSheetBuilder(Nothing)
                Dim sheet As Object
                Try
                    builder.Units = partApi.UnitCollection.FindObject("MilliMeter")
                    sheet = builder.Commit()
                Finally
                    builder.Destroy()
                End Try
                sessionApi.SheetManager.OpenSheet(sheet)
                sessionApi.SheetManager.ActiveSheet = sheet
                instance = manager.CreateRule(part, "AM", ruleName)
                logic.CreateLogicObjects(instance, sheet)
                root = instance.RuleObjectCollection.FindObject("[" & ruleName & "]")
                Dim graph As New AirfoilGraph(instance, listing:=log, editor:=logic, diagram:=sheet, ruleRoot:=root)
                graph.Build(profile, chord, chordExpr, frame)
                instance.RuleOutputReset(1)
                instance.ExecuteWithoutDependents()
            Finally
                logic.Exit()
            End Try
            Dim updateMark = s.SetUndoMark(Session.MarkVisibility.Invisible, "Update airfoil rule")
            If sessionApi.UpdateManager.DoUpdate(updateMark) <> 0 Then Throw New InvalidOperationException("NX reported an error updating the airfoil rule.")
            root.Lock()
            Return instance
        Finally
            sessionApi.EndTaskEnvironment()
        End Try
    End Function
End Module

Public Class QuietLog
    Private ReadOnly lines As New System.Text.StringBuilder()
    Private ReadOnly acceptedNames As New List(Of String)
    Public Sub WriteLine(text As String)
        lines.AppendLine(text)
    End Sub
    Public Sub Accepted(text As String)
        acceptedNames.Add(text)
    End Sub
    Public Sub DumpAccepted(s As Session)
        s.ListingWindow.Open()
        s.ListingWindow.WriteLine("Place Airfoil v8.2 - node types NX accepted (category/type):" & vbCrLf & String.Join(vbCrLf, acceptedNames.ToArray()))
    End Sub
    Public Sub Dump(s As Session)
        s.ListingWindow.Open()
        s.ListingWindow.WriteLine(lines.ToString())
    End Sub
End Class

Friend Class AirfoilGraph
    Private ReadOnly instance As Object
    Private ReadOnly rule As Object
    Private ReadOnly listing As QuietLog
    Private ReadOnly registry As New Dictionary(Of String, String())

    Private ReadOnly editorApi As Object
    Private ReadOnly sheet As Object
    Private nodeCount As Integer
    Private visuals As New Dictionary(Of Tag, Object)

    Public Sub New(active As Object, listing As QuietLog, Optional editor As Object = Nothing, Optional diagram As Object = Nothing, Optional ruleRoot As Object = Nothing)
        instance = active
        rule = If(ruleRoot, active.RuleObject)
        Me.listing = listing
        editorApi = editor
        sheet = diagram
    End Sub

    Private Function Make(label As String, categories As String, types As String) As Object
        listing.WriteLine("Creating " & label & " (" & categories & "/" & types & ")")
        Dim cacheKey = categories & "/" & types
        Dim pair As String() = Nothing
        Dim node As Object = Nothing
        If registry.TryGetValue(cacheKey, pair) Then
            node = rule.CreateNode(pair(0), pair(1))
        Else
            Dim lastError As String = ""
            For Each kind In types.Split("|"c)
                For Each category In categories.Split("|"c)
                    Try
                        node = rule.CreateNode(category, kind)
                    Catch err As NXException
                        lastError = err.Message
                    End Try
                    If node IsNot Nothing Then
                        registry.Add(cacheKey, New String(){category,kind})
                        listing.Accepted(label & " = " & category & "/" & kind & "  [" & CStr(node.NodeIdentifier) & "]")
                        Exit For
                    End If
                Next
                If node IsNot Nothing Then Exit For
            Next
            If node Is Nothing Then Throw New InvalidOperationException("NX could not create '" & label & "'. Categories [" & categories & "], types [" & types & "]. " & lastError)
        End If
        If editorApi IsNot Nothing Then
            Dim visual As Object = editorApi.CreateLogicNode(sheet, node, (nodeCount \ 4)*100, (nodeCount Mod 4)*65)
            visuals.Add(CType(node.Tag, Tag), visual)
            editorApi.RenameNode(rule, visual, label)
        End If
        nodeCount += 1
        listing.WriteLine(label & " = " & CStr(node.NodeIdentifier) & " [" & String.Join(", ", Ports(node, True)) & "] -> [" & String.Join(", ", Ports(node, False)) & "]")
        Return node
    End Function

    Private Shared Function Ports(node As Object, inputs As Boolean) As String()
        Dim names As String() = Nothing
        If inputs Then
            node.GetInputPorts(names)
        Else
            node.GetOutputPorts(names)
        End If
        Return If(names, New String(){})
    End Function

    Private Shared Function Key(value As String) As String
        Return System.Text.RegularExpressions.Regex.Replace(value.ToUpperInvariant(), "[^A-Z0-9]", "")
    End Function

    Private Shared Function Port(node As Object, inputs As Boolean, aliases As String) As String
        Dim actual = Ports(node, inputs)
        For Each aliasName In aliases.Split("|"c)
            If aliasName = "*" AndAlso actual.Length=1 Then Return actual(0)
            For Each name In actual
                If Key(name) = Key(aliasName) Then Return name
            Next
        Next
        Throw New InvalidOperationException("Missing port '" & aliases & "' on " & CStr(node.NodeIdentifier) & ". NX reported [" & String.Join(", ", actual) & "].")
    End Function

    Private Sub Wire(source As Object, outlet As String, target As Object, inlet As String)
        Dim b = Port(target, True, inlet)
        If CStr(source.NodeIdentifier)="Logic - Deconstruct" AndAlso Ports(source, False).Length=0 Then
            ' Some deconstruct nodes publish their output ports only after evaluation.
            instance.RuleOutputReset(1)
            listing.WriteLine("Evaluating dynamic ports for " & outlet & ". NX status " & CStr(instance.ExecuteWithoutDependents()))
        End If
        Dim a = Port(source, False, outlet)
        listing.WriteLine("Wiring " & CStr(source.NodeIdentifier) & "." & a & " -> " & CStr(target.NodeIdentifier) & "." & b)
        Dim connection As Object = rule.ConnectNode(source, a, target, b)
        If connection Is Nothing Then Throw New InvalidOperationException("NX could not connect " & a & " to " & b)
        listing.WriteLine("  connected")
    End Sub

    Private Function Deconstruct(label As String, source As Object, outlet As String) As Object
        Dim n = Make(label, "Logic", "Deconstruct")
        Wire(source, outlet, n, "Object|Input")
        Return n
    End Function

    Private Function Arithmetic(kind As String, label As String, left As Object, a As String, right As Object, b As String) As Object
        Dim n = Make(label, "Math", kind)
        Wire(left, a, n, "LHS|A|Left")
        Wire(right, b, n, "RHS|B|Right")
        Return n
    End Function

    Private Function ChordNode(chord As Double, chordExpr As Object, ByRef outlet As String) As Object
        If chordExpr IsNot Nothing Then
            Dim exprName As String = CStr(chordExpr.Name)
            Dim node As Object = Make("Chord", "Selection", "Expression")
            instance.CreateObjectNodeOutput(node, New NXObject(){chordExpr})
            listing.WriteLine("Chord is linked to expression " & exprName)
            ' The Expression node alone only passes whole numbers (144.3 -> 144). Route it through
            ' an Evaluate Equation node, which returns the exact decimal value.
            Dim ev As Object = Make("Evaluate chord expression", "Math", "Evaluate")
            Wire(node, "Value|Result|Output|Expression|*", ev, "Equation|Expression|Input")
            outlet = "Value|Result|Output|*"
            Return ev
        End If
        Dim size = Make("Chord", "Input", "SimpleNumber")
        listing.WriteLine("Setting chord " & CStr(chord))
        instance.CreateDoubleNodeOutput(size, New Double(){chord})
        outlet = "*"
        Return size
    End Function

    Public Sub Build(profile As List(Of Double()), chord As Double, chordExpr As Object, station As CartesianCoordinateSystem)
        Dim xs As New List(Of Double), ys As New List(Of Double)
        For Each xy In profile
            xs.Add(xy(0))
            ys.Add(xy(1))
        Next
        Dim xList=Make("Normalized X coordinates","Input","NumberList")
        Dim yList=Make("Normalized Y coordinates","Input","NumberList")
        listing.WriteLine("Setting " & CStr(xs.Count) & " X and Y values")
        instance.CreateDoubleNodeOutput(xList,xs.ToArray())
        instance.CreateDoubleNodeOutput(yList,ys.ToArray())
        listing.WriteLine("  values set")
        Dim rawPoint = Make("Normalized section points", "Math", "PointConstructV1")
        Wire(xList,"List",rawPoint,"X")
        Wire(yList,"List",rawPoint,"Y")
        Dim coordinates = Deconstruct("Normalized coordinates", rawPoint, "Point")
        Dim chordOut As String = "*"
        Dim size = ChordNode(chord, chordExpr, chordOut)
        Dim x = Arithmetic("Multiply", "Chord length (part units)", coordinates, "X", size, chordOut)
        Dim y = Arithmetic("Multiply", "Local Y", coordinates, "Y", size, chordOut)

        Dim frameNode = Make("Section CSYS", "Selection", "SelectCsys")
        listing.WriteLine("Setting station CSYS")
        instance.CreateObjectNodeOutput(frameNode, New NXObject(){station})
        Dim frame = Deconstruct("Station", frameNode, "CSYS|CoordinateSystem|Output|*")
        Dim origin = Deconstruct("Section origin", frame, "Origin|OriginPoint|Point")
        Dim xAxis = Deconstruct("Chord direction", frame, "X Axis|X Vector|X Direction|XAxisVector|XDir|X")
        Dim yAxis = Deconstruct("Upper-side direction", frame, "Y Axis|Y Vector|Y Direction|YAxisVector|YDir|Y")
        Dim xyz = Make("Section points", "Math", "PointConstructV1")
        For Each k In New String(){"X","Y","Z"}
            Dim component = k & "|" & k & "Component|" & k & "Coordinate"
            Dim direction = "IJK"("XYZ".IndexOf(k, StringComparison.Ordinal)).ToString()
            Dim a = Arithmetic("Multiply", k & " from chord", x, "Result|Output", xAxis, direction)
            Dim b = Arithmetic("Multiply", k & " from ordinate", y, "Result|Output", yAxis, direction)
            Dim delta = Arithmetic("Add", k & " displacement", a, "Result|Output", b, "Result|Output")
            Dim absolute = Arithmetic("Add", k & " in part", delta, "Result|Output", origin, component)
            Wire(absolute, "Result|Output", xyz, k)
        Next
        Dim curve = Make("Airfoil perimeter", "Geometry", "Spline")
        Wire(xyz, "Point|Output", curve, "Points|Point List")
        Dim output = Make("Section curve", "Input", "Output")
        Wire(curve, "Curve|Spline", output, "Input 1|Input|Object")
        If editorApi IsNot Nothing Then editorApi.RenameNode(rule, visuals(CType(size.Tag, Tag)), "Chord")
    End Sub
End Class
