% Run with: results = runtests('matlab/tests')
function tests = test_hsp_lib
    tests = functionTests;
end
function setupOnce(~)
    addpath(fullfile(fileparts(mfilename('fullpath')), '..', 'lib'));
end
function testSeaLevel(t)
    [T, p, rho, a] = hsp_atmosphere(0);
    verifyEqual(t, T, 288.15, 'AbsTol', 1e-9);
    verifyEqual(t, p, 101325, 'AbsTol', 1e-6);
    verifyEqual(t, rho, 1.225, 'AbsTol', 1e-3);
    verifyEqual(t, a, 340.3, 'AbsTol', 0.1);
end
function testUnits(t)
    verifyEqual(t, hsp_units(70, 'mph', 'm/s'), 31.2928, 'AbsTol', 1e-4);
    verifyEqual(t, hsp_units(1, 'in', 'mm'), 25.4, 'AbsTol', 1e-9);
end
