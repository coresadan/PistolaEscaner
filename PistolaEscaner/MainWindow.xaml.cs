using System;
using System.IO.Ports;
using System.Windows;
using System.Windows.Media;
using System.Collections.ObjectModel;
using System.Linq; // Para usar .FirstOrDefault()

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

            // Intentamos conectar al arrancar
            ConfigurarPuerto();
        }

        private void ConfigurarPuerto()
        {
            try
            {
                // 1. Obtenemos todos los nombres de puertos COM activos (COM1, COM3, etc.)
                string[] puertosDisponibles = SerialPort.GetPortNames();

                // 2. Buscamos el puerto. Aquí tomamos el primero que encuentre.
                // Si sabes que tu pistola suele ser el puerto más alto, puedes usar .LastOrDefault()
                string puertoEncontrado = puertosDisponibles.FirstOrDefault();

                if (string.IsNullOrEmpty(puertoEncontrado))
                {
                    lblStatusPort.Text = "SISTEMA: NO SE DETECTAN PUERTOS COM";
                    ledEstado.Fill = Brushes.Tomato;
                    return;
                }

                // 3. Configuramos el puerto con el nombre detectado automáticamente
                _serialPort = new SerialPort(puertoEncontrado, 9600, Parity.None, 8, StopBits.One);

                // Evento que salta cuando la pistola lee algo
                _serialPort.DataReceived += new SerialDataReceivedEventHandler(RecepcionDeDatos);

                _serialPort.Open();

                // 4. Si llegamos aquí, la conexión es exitosa
                ledEstado.Fill = new SolidColorBrush(Color.FromRgb(0, 255, 163)); // Verde flúor
                lblStatusPort.Text = $"MODO AUTO: CONECTADO EN {puertoEncontrado}";
            }
            catch (Exception ex)
            {
                lblStatusPort.Text = $"ERROR DE ENLACE: {ex.Message}";
                ledEstado.Fill = Brushes.Tomato;
            }
        }

        private void RecepcionDeDatos(object sender, SerialDataReceivedEventArgs e)
        {
            // Leemos lo que mandó la pistola
            // Usamos ReadExisting o ReadLine según cómo esté configurado el sufijo de la pistola
            string datosEntrantes = _serialPort.ReadExisting().Trim();

            // Sincronizamos con el hilo de la interfaz (UI Thread)
            Dispatcher.Invoke(() =>
            {
                if (!string.IsNullOrEmpty(datosEntrantes))
                {
                    // 1. Actualizamos el texto gigante con efecto Glow
                    txtCodigoGrande.Text = datosEntrantes;

                    // 2. Feedback visual de lectura
                    txtTipoCodigo.Text = $"LECTURA EXITOSA - {DateTime.Now:HH:mm:ss}";

                    // 3. Añadimos al historial (el más nuevo arriba)
                    Historial.Insert(0, $"{DateTime.Now:HH:mm:ss} >> {datosEntrantes}");

                    // Opcional: Limitar historial a los últimos 20 para no saturar
                    if (Historial.Count > 20) Historial.RemoveAt(20);
                }
            });
        }

        // Importante: Liberar el puerto al cerrar la App
        protected override void OnClosed(EventArgs e)
        {
            try
            {
                if (_serialPort != null && _serialPort.IsOpen)
                {
                    _serialPort.DataReceived -= RecepcionDeDatos; // Desuscribirse
                    _serialPort.Close();
                    _serialPort.Dispose();
                }
            }
            catch { /* Ignorar errores al cerrar */ }

            base.OnClosed(e);
        }
    }
}