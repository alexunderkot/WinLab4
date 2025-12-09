using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Media.Media3D;
using System.Windows.Media.Animation;
using NAudio.Dsp;
using NAudio.Wave;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.CoreAudioApi;
using System.Runtime.InteropServices;
using System.Timers;
using System.Windows.Threading;

namespace WinLab4
{
    public partial class Function3DView : UserControl
    {
        private PerspectiveCamera _camera;
        private double _angleX = 0;
        private double _angleY = 0;
        private Point _lastPosition;
        private bool _isRightMouseDown = false;
        private Func<double[,], double, double, Brush> _createGradientBrushMethod;
        private Model3DGroup _modelGroup;
        private DispatcherTimer _audioUpdateTimer;


        public Function3DView()
        {
            InitializeComponent();
            Initialize3D();
            _createGradientBrushMethod = CreateGradientBrush;
        }

        public void SetGradientBrushMethod(Func<double[,], double, double, Brush> createGradientBrushMethod)
        {
            if (createGradientBrushMethod is null) return;
            _createGradientBrushMethod = createGradientBrushMethod ?? throw new ArgumentNullException(nameof(createGradientBrushMethod));
        }

        private void Initialize3D()
        {
            _camera = new PerspectiveCamera
            {
                Position = new Point3D(0, 0, 5),
                LookDirection = new Vector3D(0, 0, -5),
                UpDirection = new Vector3D(0, 1, 0),
                FieldOfView = 60
            };
            Viewport.Camera = _camera;

            _modelGroup = new Model3DGroup();

            var directionalLight = new DirectionalLight
            {
                Color = Colors.White,
                Direction = new Vector3D(-1, -1, -1)
            };
            _modelGroup.Children.Add(directionalLight);

            var ambientLight = new AmbientLight
            {
                Color = Colors.Gray
            };
            _modelGroup.Children.Add(ambientLight);

            var modelVisual = new ModelVisual3D
            {
                Content = _modelGroup
            };
            Viewport.Children.Add(modelVisual);

            this.MouseRightButtonDown += Function3DView_MouseRightButtonDown;
            this.MouseRightButtonUp += Function3DView_MouseRightButtonUp;
            this.MouseMove += Function3DView_MouseMove;
        }

        public void SetData(double[,] data)
        {
            DataContext = data;

            if (data == null)
                throw new ArgumentNullException(nameof(data));

            while (_modelGroup.Children.Count > 2)
            {
                _modelGroup.Children.RemoveAt(2);
            }

            var mesh = new MeshGeometry3D();

            int rows = data.GetLength(0);
            int cols = data.GetLength(1);
            double stepX = 2.0 / (cols - 1);
            double stepY = 2.0 / (rows - 1);

            double zMin = double.MaxValue;
            double zMax = double.MinValue;
            foreach (var value in data)
            {
                if (value < zMin) zMin = value;
                if (value > zMax) zMax = value;
            }
            double zRange = zMax - zMin;

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    double z = data[y, x];
                    mesh.Positions.Add(new Point3D(x * stepX - 1, y * stepY - 1, z));

                    mesh.TextureCoordinates.Add(new Point((x) / (double)(cols - 1), (y) / (double)(rows - 1)));
                }
            }

            for (int y = 0; y < rows - 1; y++)
            {
                for (int x = 0; x < cols - 1; x++)
                {
                    int index = y * cols + x;

                    mesh.TriangleIndices.Add(index);
                    mesh.TriangleIndices.Add(index + cols);
                    mesh.TriangleIndices.Add(index + 1);

                    mesh.TriangleIndices.Add(index + 1);
                    mesh.TriangleIndices.Add(index + cols);
                    mesh.TriangleIndices.Add(index + cols + 1);
                }
            }

            var material = new DiffuseMaterial(_createGradientBrushMethod(data, zMin, zMax));

            var geometryModel = new GeometryModel3D(mesh, material);
            geometryModel.BackMaterial = material; 

            _modelGroup.Children.Add(geometryModel);
        }


        public Brush CreateGradientTransfusionBrush(double[,] data, double zMin, double zMax)
        {
            var gradientBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                MappingMode = BrushMappingMode.RelativeToBoundingBox
            };

            var gradientStop1 = new GradientStop(Colors.Yellow, 0);
            var gradientStop2 = new GradientStop(Colors.Red, 0.5);
            var gradientStop3 = new GradientStop(Colors.Blue, 1);

            gradientBrush.GradientStops.Add(gradientStop1);
            gradientBrush.GradientStops.Add(gradientStop2);
            gradientBrush.GradientStops.Add(gradientStop3);

            var animation1 = new ColorAnimation
            {
                From = Colors.Yellow,
                To = Colors.Green,
                Duration = TimeSpan.FromSeconds(1),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };
            gradientStop1.BeginAnimation(GradientStop.ColorProperty, animation1);

            var animation2 = new ColorAnimation
            {
                From = Colors.Red,
                To = Colors.Purple,
                Duration = TimeSpan.FromSeconds(1),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };
            gradientStop2.BeginAnimation(GradientStop.ColorProperty, animation2);

            var animation3 = new ColorAnimation
            {
                From = Colors.Blue,
                To = Colors.Orange,
                Duration = TimeSpan.FromSeconds(1),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };
            gradientStop3.BeginAnimation(GradientStop.ColorProperty, animation3);

            return gradientBrush;
        }

        public Brush CreateGradientBrush(double[,] data, double zMin, double zMax)
        {
            int rows = data.GetLength(0);
            int cols = data.GetLength(1);
            var bitmap = new System.Windows.Media.Imaging.WriteableBitmap(cols, rows, 96, 96, PixelFormats.Bgra32, null);

            byte[] pixels = new byte[cols * rows * 4];

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    double z = data[y, x];
                    double normalized = (z - zMin) / (zMax - zMin);
                    normalized = Math.Max(0, Math.Min(1, normalized));

                    Color color = InterpolateColor(Colors.Blue, Colors.Red, normalized);

                    int index = (y * cols + x) * 4;
                    pixels[index] = color.B;
                    pixels[index + 1] = color.G;
                    pixels[index + 2] = color.R;
                    pixels[index + 3] = color.A;
                }
            }

            bitmap.WritePixels(new Int32Rect(0, 0, cols, rows), pixels, cols * 4, 0);

            var imageBrush = new ImageBrush(bitmap)
            {
                Viewport = new Rect(0, 0, 1, 1),
                ViewportUnits = BrushMappingMode.RelativeToBoundingBox,
                TileMode = TileMode.None,
                Stretch = Stretch.Fill
            };

            return imageBrush;
        }

        private Color InterpolateColor(Color from, Color to, double t)
        {
            byte a = (byte)(from.A + (to.A - from.A) * t);
            byte r = (byte)(from.R + (to.R - from.R) * t);
            byte g = (byte)(from.G + (to.G - from.G) * t);
            byte b = (byte)(from.B + (to.B - from.B) * t);
            return Color.FromArgb(a, r, g, b);
        }

        #region Обработка событий мыши для вращения

        private void Function3DView_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            _isRightMouseDown = true;
            _lastPosition = e.GetPosition(this);
            this.CaptureMouse();
        }

        private void Function3DView_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isRightMouseDown = false;
            this.ReleaseMouseCapture();
        }

        private void Function3DView_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isRightMouseDown)
            {
                Point currentPosition = e.GetPosition(this);
                double deltaX = currentPosition.X - _lastPosition.X;
                double deltaY = currentPosition.Y - _lastPosition.Y;

                _angleY += deltaX * 0.5;
                _angleX += deltaY * 0.5;

                ApplyRotation();

                _lastPosition = currentPosition;
            }
        }

        private void ApplyRotation()
        {
            var transformGroup = new Transform3DGroup();

            var rotateY = new AxisAngleRotation3D(new Vector3D(0, 1, 0), _angleY);
            var rotateTransformY = new RotateTransform3D(rotateY);

            var rotateX = new AxisAngleRotation3D(new Vector3D(1, 0, 0), _angleX);
            var rotateTransformX = new RotateTransform3D(rotateX);

            transformGroup.Children.Add(rotateTransformY);
            transformGroup.Children.Add(rotateTransformX);

            _camera.Transform = transformGroup;
        }

        #endregion
    }
}
