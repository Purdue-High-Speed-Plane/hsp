function out = hsp_units(value, from, to)
%HSP_UNITS Convert between a few units the club uses.
%   out = hsp_units(70, 'mph', 'm/s')
%   Supported: m/s, mph, kt, km/h, ft/s | m, ft, in, mm | kg, lb, g | N, lbf, kgf
    tbl = containers.Map( ...
        {'m/s','mph','kt','km/h','ft/s','m','ft','in','mm','kg','lb','g','N','lbf','kgf'}, ...
        [1, 0.44704, 0.514444, 1/3.6, 0.3048, 1, 0.3048, 0.0254, 0.001, 1, 0.45359237, 0.001, 1, 4.4482216, 9.80665]);
    if ~isKey(tbl, from) || ~isKey(tbl, to)
        error('hsp_units:unknown', 'Unsupported unit.');
    end
    out = value * tbl(from) / tbl(to);
end
