using System.IO.Ports;

namespace iot.Services
{
    public class SerialSensorService
    {
        private readonly SerialPort _serialPort;
        private bool _connected;                                  // ახალი

        public event Action<bool>? OnPersonDetected;
        public event Action? OnConnectionLost;

        public string? LastError { get; private set; }
        public bool IsConnected => _connected;                    // შეცვლილი

        public SerialSensorService()
        {
            _serialPort = new SerialPort
            {
                NewLine = "\n",
                ReadTimeout = 1000,
                DtrEnable = true
            };
            _serialPort.DataReceived += SerialPort_DataReceived;
            _serialPort.ErrorReceived += (s, e) => OnConnectionLost?.Invoke();
        }

        public static string[] GetPorts() => SerialPort.GetPortNames();

        public bool Connect(string portName, int baudRate = 9600)
        {
            try
            {
                if (_serialPort.IsOpen) _serialPort.Close();
                _serialPort.PortName = portName;
                _serialPort.BaudRate = baudRate;
                _serialPort.Open();
                _connected = true;                                // ახალი
                LastError = null;
                return true;
            }
            catch (Exception ex)
            {
                _connected = false;                               // ახალი
                LastError = ex.Message;
                AppServices_LogError(ex);
                return false;
            }
        }

        public void Send(string command)
        {
            try
            {
                if (_connected && _serialPort.IsOpen) _serialPort.WriteLine(command);
            }
            catch (Exception ex)
            {
                AppServices_LogError(ex);
                OnConnectionLost?.Invoke();
            }
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string data = _serialPort.ReadLine().Trim();
                if (data.Contains("PRESENCE")) OnPersonDetected?.Invoke(false);   // შებრუნებული
                else if (data.Contains("EMPTY")) OnPersonDetected?.Invoke(true);  // შებრუნებული
            }
            catch (TimeoutException) { }
            catch (Exception ex)
            {
                AppServices_LogError(ex);
                OnConnectionLost?.Invoke();
            }
        }

        public void Disconnect()
        {
            _connected = false;                                   // ახალი, პირველივე ხაზად
            try
            {
                if (_serialPort.IsOpen) _serialPort.Close();
            }
            catch (Exception ex)
            {
                AppServices_LogError(ex);
            }
        }

        public bool IsAlive()
        {
            if (!_connected) return false;                        // შეცვლილი
            try
            {
                _ = _serialPort.BytesToRead;
                _ = _serialPort.CtsHolding;
                return true;
            }
            catch
            {
                return false;   // მოწყობილობა ამოღებულია
            }
        }

        private static void AppServices_LogError(Exception ex)
            => System.Diagnostics.Debug.WriteLine("Serial error: " + ex.Message);
    }
}