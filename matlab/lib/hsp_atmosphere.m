function [T, p, rho, a] = hsp_atmosphere(h)
%HSP_ATMOSPHERE ISA standard atmosphere, troposphere (0 to 11000 m).
%   [T,p,rho,a] = hsp_atmosphere(h) with h geometric altitude in m.
%   Outputs: T [K], p [Pa], rho [kg/m^3], a [m/s].
    if any(h < 0 | h > 11000)
        error('hsp_atmosphere:range', 'Altitude must be 0 to 11000 m.');
    end
    T0 = 288.15; p0 = 101325; L = 0.0065; g = 9.80665; R = 287.0531; gamma = 1.4;
    T = T0 - L .* h;
    p = p0 .* (T ./ T0) .^ (g / (R * L));
    rho = p ./ (R .* T);
    a = sqrt(gamma * R .* T);
end
