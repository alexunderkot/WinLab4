using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using NAudio.Wave;
using NAudio.Dsp;
using System.Linq;
using MathNet.Numerics.IntegralTransforms;
using System.Numerics;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Media.Media3D;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.CoreAudioApi;
using System.Runtime.InteropServices;
using System.Timers;

namespace WinLab4
{
    public partial class MainWindow : Window
    {
        private Func<double[,], double, double, Brush> _currentGradientMethod;
        private bool flag = false;

        public MainWindow()
        {
            InitializeComponent();
            InitializeTabs();
            InitializeAudioCapture();
        }

        private void InitializeTabs()
        {

            AddFunctionTab("Функция 1: Sin(πx) * Sin(πy)", GenerateSinFunction);
            AddFunctionTab("Функция 2: x * y", GenerateLinearFunction);
            AddFunctionTab("Функция 3: Cos(πx) * Cos(πy)", GenerateCosFunction);

            if (MainTabControl.Items.Count > 0 &&
                MainTabControl.Items[0] is TabItem firstTab &&
                firstTab.Content is Function3DView firstFunctionView)
            {
                _currentGradientMethod = firstFunctionView.CreateGradientBrush;
            }
            else
            {
                _currentGradientMethod = (data, zMin, zMax) => Brushes.Gray;
            }
        }

        private void AddFunctionTab(string header, Func<double[,]> generateFunction)
        {
            var tab = new TabItem
            {
                Header = header
            };

            var functionView = new Function3DView();
            functionView.SetGradientBrushMethod(_currentGradientMethod);
            functionView.SetData(generateFunction());

            tab.Content = functionView;
            MainTabControl.Items.Add(tab);
        }

        private void GradientSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MainTabControl == null) return;

            if (MainTabControl.Items[0] is TabItem firstTab &&
            firstTab.Content is Function3DView firstFunctionView)
            {
                if (GradientSelector.SelectedIndex == 0)
                {
                    _currentGradientMethod = firstFunctionView.CreateGradientBrush;
                    flag = false;
                }
                else if (GradientSelector.SelectedIndex == 1)
                {
                    _currentGradientMethod = firstFunctionView.CreateGradientTransfusionBrush;
                    flag = false;
                }
                else if (GradientSelector.SelectedIndex == 2)
                {
                    flag = true;
                }
            }

            foreach (TabItem tab in MainTabControl.Items)
            {
                if (tab.Content is Function3DView functionView)
                {
                    functionView.SetGradientBrushMethod(_currentGradientMethod);
                    functionView.SetData(functionView.DataContext as double[,]);
                }
            }
        }

        #region Audio

        private IWaveIn _waveIn; 

        private void InitializeAudioCapture()
        {
            _waveIn = new WaveInEvent
            {
                DeviceNumber = 0,
                WaveFormat = new WaveFormat(44100, 1)
            };

            _waveIn.DataAvailable += OnDataAvailable;
            _waveIn.StartRecording();
        }

        #endregion

        #region Frequency

        private void OnDataAvailable(object sender, WaveInEventArgs e)
        {
            int bytesPerSample = 2; 
            int sampleCount = e.Buffer.Length / bytesPerSample;
            MathNet.Numerics.Complex32[] complexSamples = new MathNet.Numerics.Complex32[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                short sample = BitConverter.ToInt16(e.Buffer, i * bytesPerSample);
                complexSamples[i] = new MathNet.Numerics.Complex32((float)(sample/32768.0),0);
            }

            Fourier.Forward(complexSamples, FourierOptions.Default);

            double lowFreq = 0, midFreq = 0, highFreq = 0;
            int lowLimit = 250;  
            int midLimit = 500;
            int highLimit = 1000; 

            for (int i = 0; i < sampleCount / 2; i++)
            {
                double magnitude = complexSamples[i].Magnitude;
                double frequency = i * (44100 / sampleCount);

                if (frequency <= lowLimit)
                    lowFreq += magnitude;
                else if (frequency <= midLimit)
                    midFreq += magnitude;
                else if (frequency <= highLimit)
                    highFreq += magnitude;
            }

            double total = lowFreq + midFreq + highFreq;
            if (total > 0)
            {
                lowFreq /= total;
                midFreq /= total;
                highFreq /= total;
            }

            Application.Current.Dispatcher.Invoke(() =>
            {
                if (flag) UpdateFrequencyGradient(lowFreq, midFreq, highFreq);
            });
        }

        private void UpdateFrequencyGradient(double low, double mid, double high)
        {
            LinearGradientBrush gradientBrush;

            if (low >= mid && low >= high)
            {
                gradientBrush = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops =
                        {
                            new GradientStop (Colors.Red, 0),
                            new GradientStop (Colors.Green, 1)
                        }
                };
                var anim1 = new ColorAnimation
                {
                    From = Colors.Red,
                    To = Colors.Red,
                    Duration = TimeSpan.FromSeconds(1),
                    AutoReverse = false,
                };
                gradientBrush.GradientStops[0].BeginAnimation(GradientStop.ColorProperty, anim1);
                var anim2 = new ColorAnimation
                {
                    From = Colors.Green,
                    To = Colors.Green,
                    Duration = TimeSpan.FromSeconds(1),
                    AutoReverse = false,
                };
                gradientBrush.GradientStops[1].BeginAnimation(GradientStop.ColorProperty, anim2);

            }

            else if (mid >= low && mid >= high)
            {
                gradientBrush = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops =
                        {
                            new GradientStop (Colors.Red, 0),
                            new GradientStop (Colors.Green, 0.75)
                        }
                };

                var anim1 = new ColorAnimation
                {
                    From = Colors.Red,
                    To = Colors.Green,
                    Duration = TimeSpan.FromSeconds(1),
                    AutoReverse = false,
                };
                gradientBrush.GradientStops[0].BeginAnimation(GradientStop.ColorProperty, anim1);
                var anim2 = new ColorAnimation
                {
                    From = Colors.Green,
                    To = Colors.Green,
                    Duration = TimeSpan.FromSeconds(1),
                    AutoReverse = false,
                };
                gradientBrush.GradientStops[1].BeginAnimation(GradientStop.ColorProperty, anim2);

            }

            else 
            {
                gradientBrush = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops =
                        {
                            new GradientStop (Colors.Red, 0),
                            new GradientStop (Colors.Green, 0.5)
                        }
                };

                var anim = new ColorAnimation
                {
                    From = Colors.Red,
                    To = Colors.Green,
                    Duration = TimeSpan.FromSeconds(1),
                    AutoReverse = false,
                };
                gradientBrush.GradientStops[0].BeginAnimation(GradientStop.ColorProperty, anim);

            }


            foreach (TabItem tab in MainTabControl.Items)
            {
                if (tab.Content is Function3DView functionView)
                {
                    functionView.SetGradientBrushMethod((data, zMin, zMax) => gradientBrush);
                    functionView.SetData(functionView.DataContext as double[,]);
                }
            }
        }


        #endregion

        #region Functions
        private double[,] GenerateSinFunction()
        {
            int size = 50;
            double[,] data = new double[size, size];
            for (int y = 0; y < size; y++)
            {
                double yNorm = y / (double)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    double xNorm = x / (double)(size - 1);
                    data[y, x] = Math.Sin(Math.PI * xNorm) * Math.Sin(Math.PI * yNorm);
                }
            }
            return data;
        }

        private double[,] GenerateLinearFunction()
        {
            int size = 50;
            double[,] data = new double[size, size];
            for (int y = 0; y < size; y++)
            {
                double yNorm = y / (double)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    double xNorm = x / (double)(size - 1);
                    data[y, x] = xNorm * yNorm;
                }
            }
            return data;
        }

        private double[,] GenerateCosFunction()
        {
            int size = 50;
            double[,] data = new double[size, size];
            for (int y = 0; y < size; y++)
            {
                double yNorm = y / (double)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    double xNorm = x / (double)(size - 1);
                    data[y, x] = Math.Cos(Math.PI * xNorm) * Math.Cos(Math.PI * yNorm);
                }
            }
            return data;
        }
        #endregion
    }
}
