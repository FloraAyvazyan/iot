using System.IO.Ports;

namespace iot.Services
{
    public class SerialSensorService
    {
        private readonly SerialPort _serialPort;
        public event Action<bool>? OnPersonDetected;

        public bool IsConnected => _serialPort.IsOpen;

        public SerialSensorService()
        {
            _serialPort = new SerialPort
            {
                NewLine = "\n",
                ReadTimeout = 1000,
                DtrEnable = true
            };
            _serialPort.DataReceived += SerialPort_DataReceived;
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
                return true;
            }
            catch (Exception ex)
            {
                AppServices_LogError(ex);
                return false;
            }
        }

        public void Send(string command)
        {
            try
            {
                if (_serialPort.IsOpen) _serialPort.WriteLine(command);
            }
            catch (Exception ex) { AppServices_LogError(ex); }
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string data = _serialPort.ReadLine().Trim();
                if (data.Contains("PRESENCE")) OnPersonDetected?.Invoke(true);
                else if (data.Contains("EMPTY")) OnPersonDetected?.Invoke(false);
            }
            catch (TimeoutException) { }
            catch (Exception ex) { AppServices_LogError(ex); }
        }

        public void Disconnect()
        {
            try
            {
                if (_serialPort.IsOpen) _serialPort.Close();
            }
            catch (Exception ex)
            {
                AppServices_LogError(ex);
            }
        }

        private static void AppServices_LogError(Exception ex)
            => System.Diagnostics.Debug.WriteLine("Serial error: " + ex.Message);
    }
}