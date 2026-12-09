"""Synthetic standalone viewer lifecycle checks; no project or device input."""
import gc
import json
import statistics
import time

import numpy as np
import vtk
from vtk.util.numpy_support import vtk_to_numpy


def pixels(window):
    capture = vtk.vtkWindowToImageFilter()
    capture.SetInput(window)
    capture.ReadFrontBufferOff()
    capture.ShouldRerenderOff()
    capture.Update()
    return vtk_to_numpy(capture.GetOutput().GetPointData().GetScalars()).copy()


def rss_mib():
    with open('/proc/self/status', encoding='ascii') as status:
        for line in status:
            if line.startswith('VmRSS:'):
                return round(int(line.split()[1]) / 1024, 2)
    raise RuntimeError('VmRSS unavailable')


def cycle():
    window = vtk.vtkEGLRenderWindow()
    window.SetOffScreenRendering(1)
    window.SetMultiSamples(0)
    window.SetSize(320, 240)
    renderer = vtk.vtkRenderer()
    renderer.SetBackground(0.12, 0.17, 0.24)
    window.AddRenderer(renderer)
    try:
        window.Render()
        blank = pixels(window)
        source = vtk.vtkSphereSource()
        source.SetThetaResolution(96)
        source.SetPhiResolution(96)
        source.Update()
        mesh = source.GetOutput()
        before = mesh.GetMTime()
        mapper = vtk.vtkPolyDataMapper()
        mapper.SetInputConnection(source.GetOutputPort())
        actor = vtk.vtkActor()
        actor.SetMapper(mapper)
        renderer.AddActor(actor)
        renderer.ResetCamera()
        window.Render()
        assert np.any(pixels(window) != blank)
        camera = renderer.GetActiveCamera()
        camera.ParallelProjectionOn()
        window.Render()
        assert np.any(pixels(window) != blank)
        camera.ParallelProjectionOff()
        window.Render()
        assert mesh.GetMTime() == before
        renderer.RemoveActor(actor)
        window.Render()
        assert renderer.GetActors().GetNumberOfItems() == 0
        assert np.array_equal(pixels(window), blank)
        return mesh.GetNumberOfCells()
    finally:
        window.Finalize()


def main():
    timings, memory = [], [rss_mib()]
    for index in range(20):
        start = time.perf_counter()
        cells = cycle()
        gc.collect()
        timings.append((time.perf_counter() - start) * 1000)
        if (index + 1) % 5 == 0:
            memory.append(rss_mib())
    print(json.dumps({'vtk': vtk.vtkVersion.GetVTKVersion(), 'cycles': len(timings),
                      'triangles': cells, 'median_cycle_ms': round(statistics.median(timings), 2),
                      'max_cycle_ms': round(max(timings), 2),
                      'rss_mib_at_0_5_10_15_20': memory}, indent=2))


if __name__ == '__main__':
    main()
