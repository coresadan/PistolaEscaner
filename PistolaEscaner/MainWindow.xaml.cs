using System;
using System.IO.Ports;
using System.Windows;
using System.Windows.Media;
using System.Collections.ObjectModel;

namespace PistolaEscaner
{
    public partial class MainWindow : Window
    {
        // El motor que escucha a la pistola
        private SerialPort _serialPort;

        // Lista para el historial (se actualiza sola en la pantalla)
        public ObservableCollection<string> Historial { get; set; } = new ObservableCollection<string>();

        public MainWindow()
        {
            InitializeComponent();
            lstHistorial.ItemsSource = Historial; // Conectamos la lista visual con los datos
            ConfigurarPuerto();
        }

        private void ConfigurarPuerto()
        {
            try
            {
                // ⚠️ AJUSTE: Cambia "COM6" por el número de puerto que use tu pistola
                _serialPort = new SerialPort("COM21", 9600, Parity.None, 8, StopBits.One);

                // Evento que salta cuando la pistola lee algo
                _serialPort.DataReceived += new SerialDataReceivedEventHandler(RecepcionDeDatos);

                _serialPort.Open();

                // Si se abre bien, ponemos el LED en verde
                ledEstado.Fill = new SolidColorBrush(Color.FromRgb(0, 255, 163));
                lblStatusPort.Text = $"CONECTADO EN {_serialPort.PortName}";
            }
            catch (Exception ex)
            {
                lblStatusPort.Text = "ERROR: NO SE ENCONTRÓ LA PISTOLA";
                ledEstado.Fill = Brushes.Tomato;
            }
        }

        private void RecepcionDeDatos(object sender, SerialDataReceivedEventArgs e)
        {
            // Leemos lo que mandó la pistola
            string datosEntrantes = _serialPort.ReadExisting().Trim();

            // Como el puerto serie corre en un hilo distinto a la ventana,
            // usamos Dispatcher.Invoke para poder tocar los elementos visuales.
            Dispatcher.Invoke(() =>
            {
                if (!string.IsNullOrEmpty(datosEntrantes))
                {
                    // 1. Actualizamos el texto gigante con efecto Glow
                    txtCodigoGrande.Text = datosEntrantes;

                    // 2. Actualizamos el tipo de código (simulado para impresionar)
                    txtTipoCodigo.Text = $"LECTURA EXITOSA - {DateTime.Now:HH:mm:ss}";

                    // 3. Añadimos al historial (al principio de la lista)
                    Historial.Insert(0, $"{DateTime.Now:HH:mm:ss} -> {datosEntrantes}");
                }
            });
        }

        // Cerramos el puerto al cerrar el programa para no dejarlo bloqueado
        protected override void OnClosed(EventArgs e)
        {
            if (_serialPort != null && _serialPort.IsOpen)
                _serialPort.Close();
            base.OnClosed(e);
        }
    }
}