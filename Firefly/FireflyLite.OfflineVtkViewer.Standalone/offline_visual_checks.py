"""Standalone synthetic VTK rendering checks. No project or device data."""
import tempfile
from pathlib import Path
import numpy as np
import vtk
from vtk.util.numpy_support import vtk_to_numpy, numpy_to_vtk


def pixels(window):
    capture = vtk.vtkWindowToImageFilter()
    capture.SetInput(window)
    capture.ReadFrontBufferOff()
    capture.ShouldRerenderOff()
    capture.Update()
    return vtk_to_numpy(capture.GetOutput().GetPointData().GetScalars()).copy()


def main():
    window = vtk.vtkEGLRenderWindow()
    window.SetOffScreenRendering(1)
    window.SetSize(640, 480)
    window.SetMultiSamples(0)
    renderer = vtk.vtkRenderer()
    renderer.SetBackground(0.12, 0.17, 0.24)
    window.AddRenderer(renderer)
    interactor = vtk.vtkRenderWindowInteractor()
    interactor.SetRenderWindow(window)
    axes = vtk.vtkAxesActor()
    marker = vtk.vtkOrientationMarkerWidget()
    try:
        window.Render()
        empty = pixels(window)
        marker.SetOrientationMarker(axes)
        marker.SetInteractor(interactor)
        marker.SetViewport(0, 0, 0.18, 0.18)
        for _ in range(10):
            marker.SetEnabled(1)
            marker.InteractiveOff()
            window.Render()
            shown = pixels(window)
            changed = int(np.any(shown != empty, axis=1).sum())
            assert changed > 0, 'marker not visible'
            marker.SetEnabled(0)
            window.Render()
            assert np.array_equal(pixels(window), empty), 'marker did not clear'
            assert window.GetRenderers().GetNumberOfItems() == 1
        print('PASS marker 10/10; changed pixels:', changed, flush=True)
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'checker.bmp'
            y, x = np.indices((128, 128))
            colors = np.where(((x//16+y//16)%2)[..., None] == 0,
                              [222, 229, 239], [65, 112, 163]).astype(np.uint8)
            image = vtk.vtkImageData()
            image.SetDimensions(128, 128, 1)
            image.GetPointData().SetScalars(numpy_to_vtk(colors.reshape(-1, 3), deep=True))
            writer = vtk.vtkBMPWriter()
            writer.SetFileName(str(path))
            writer.SetInputData(image)
            writer.Write()
            for _ in range(10):
                reader = vtk.vtkBMPReader()
                reader.SetFileName(str(path))
                reader.Update()
                texture = vtk.vtkTexture()
                texture.SetInputConnection(reader.GetOutputPort())
                texture.InterpolateOn()
                plane = vtk.vtkPlaneSource()
                mapper = vtk.vtkPolyDataMapper()
                mapper.SetInputConnection(plane.GetOutputPort())
                actor = vtk.vtkActor()
                actor.SetMapper(mapper)
                actor.SetTexture(texture)
                actor.GetProperty().LightingOff()
                renderer.AddActor(actor)
                renderer.ResetCamera()
                window.Render()
                rendered = pixels(window)
                changed = int(np.any(rendered != empty, axis=1).sum())
                assert changed > 1000, 'texture not visible'
                light_count = int(np.all(rendered == [222,229,239], axis=1).sum())
                dark_count = int(np.all(rendered == [65,112,163], axis=1).sum())
                assert min(light_count, dark_count) > 100, 'checker colors absent'
                renderer.RemoveActor(actor)
                window.Render()
                assert np.array_equal(pixels(window), empty), 'texture did not clear'
                assert renderer.GetActors().GetNumberOfItems() == 0
            print('PASS checker 10/10; changed pixels:', changed, 'light:', light_count, 'dark:', dark_count, flush=True)
            del reader, texture, plane, mapper, actor, writer, image
        assert not path.exists()
        print('PASS temporary directory cleanup; VTK', vtk.vtkVersion.GetVTKVersion(), flush=True)
    finally:
        marker.SetEnabled(0)
        window.Finalize()


if __name__ == '__main__':
    main()
