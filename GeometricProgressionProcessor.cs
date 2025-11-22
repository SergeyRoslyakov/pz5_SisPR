using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pz5_SisPR
{
    public class GeometricProgressionProcessor
    {
        private Thread _generatorThread;
        private Thread _printerThread;
        private volatile bool _isRunning;
        private volatile bool _isPaused;
        private AutoResetEvent _dataReadyEvent;
        private AutoResetEvent _pauseEvent;
        private object _lockObject;

        private double _currentValue;
        private double _lastGeneratedValue;
        private const double INITIAL_VALUE = 2.0;
        private const double RATIO = 2.0;
        private const double PAUSE_THRESHOLD = 100.0; // Значение для блокировки
        private const double CRITICAL_THRESHOLD = 1000.0; // Критическое значение для аварийного завершения
        private const int PAUSE_DURATION = 3000; // Время блокировки в миллисекундах

        public GeometricProgressionProcessor()
        {
            _isRunning = false;
            _isPaused = false;
            _dataReadyEvent = new AutoResetEvent(false);
            _pauseEvent = new AutoResetEvent(false);
            _lockObject = new object();
            _currentValue = INITIAL_VALUE;
        }

        public void StartProcessing()
        {
            _isRunning = true;

            // Поток-генератор геометрической прогрессии
            _generatorThread = new Thread(GenerateProgression)
            {
                Name = "GeneratorThread"
            };

            // Поток-выводчик данных
            _printerThread = new Thread(PrintData)
            {
                Name = "PrinterThread"
            };

            Console.WriteLine($"Запуск потоков:");
            Console.WriteLine($"- {_generatorThread.Name}");
            Console.WriteLine($"- {_printerThread.Name}");
            Console.WriteLine($"Прогрессия: начальное значение = {INITIAL_VALUE}, множитель = {RATIO}");
            Console.WriteLine($"Блокировка при значении: {PAUSE_THRESHOLD}");
            Console.WriteLine($"Аварийное завершение при значении: {CRITICAL_THRESHOLD}");
            Console.WriteLine(new string('-', 50));

            _generatorThread.Start();
            _printerThread.Start();
        }

        private void GenerateProgression()
        {
            try
            {
                while (_isRunning)
                {
                    // Проверка на критическое значение для аварийного завершения
                    if (_currentValue >= CRITICAL_THRESHOLD)
                    {
                        Console.WriteLine($"🚨 КРИТИЧЕСКОЕ ЗНАЧЕНИЕ ДОСТИГНУТО: {_currentValue}");
                        Console.WriteLine("Инициируется аварийное завершение генератора...");
                        Thread.Sleep(1000); // Задержка для демонстрации
                        break;
                    }

                    // Проверка условия для блокировки
                    if (_currentValue >= PAUSE_THRESHOLD && !_isPaused)
                    {
                        Console.WriteLine($"⏸️ ДОСТИГНУТО ЗНАЧЕНИЕ ДЛЯ БЛОКИРОВКИ: {_currentValue}");
                        Console.WriteLine($"Блокировка потока на {PAUSE_DURATION / 1000} секунд...");

                        _isPaused = true;
                        Thread.Sleep(PAUSE_DURATION); // Блокировка потока

                        Console.WriteLine($"▶️ ВОЗОБНОВЛЕНИЕ РАБОТЫ ПОТОКА");
                        _isPaused = false;
                    }

                    lock (_lockObject)
                    {
                        _lastGeneratedValue = _currentValue;
                        _currentValue *= RATIO; // Генерация следующего элемента прогрессии
                    }

                    _dataReadyEvent.Set(); // Сигнал о готовности данных
                    Thread.Sleep(500); // Задержка для наглядности
                }
            }
            catch (ThreadAbortException)
            {
                Console.WriteLine($"🛑 {Thread.CurrentThread.Name}: Получен запрос на аварийное завершение");
                Thread.ResetAbort(); // Предотвращаем автоматическое завершение
                Console.WriteLine($"🔓 {Thread.CurrentThread.Name}: Аварийное завершение отменено, поток продолжает работу");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в генераторе: {ex.Message}");
            }
            finally
            {
                Console.WriteLine($"✅ {Thread.CurrentThread.Name}: Завершил работу");
            }
        }

        private void PrintData()
        {
            try
            {
                while (_isRunning)
                {
                    _dataReadyEvent.WaitOne(); // Ожидание данных от генератора

                    if (!_isRunning) break;

                    lock (_lockObject)
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {Thread.CurrentThread.Name}: Получено значение = {_lastGeneratedValue:F2}");

                        // Мониторинг состояния генератора
                        if (_generatorThread.ThreadState == ThreadState.Running && _isPaused)
                        {
                            Console.WriteLine($"📊 Монитор: Генератор заблокирован, состояние: {_generatorThread.ThreadState}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в принтере: {ex.Message}");
            }
            finally
            {
                Console.WriteLine($"✅ {Thread.CurrentThread.Name}: Завершил работу");
            }
        }

        // Метод для безопасной остановки потоков
        public void StopProcessing()
        {
            _isRunning = false;
            _dataReadyEvent.Set(); // Разблокируем ожидающий поток

            // Даем потокам время на завершение
            if (_printerThread != null && _printerThread.IsAlive)
                _printerThread.Join(1000);

            if (_generatorThread != null && _generatorThread.IsAlive)
                _generatorThread.Join(1000);

            // Принудительное завершение если потоки еще живы
            if (_generatorThread != null && _generatorThread.IsAlive)
            {
                Console.WriteLine("Принудительное завершение генератора...");
                try
                {
                    _generatorThread.Abort();
                }
                catch (ThreadStateException)
                {
                    Console.WriteLine("Поток генератора в недопустимом состоянии для Abort");
                }
            }
        }
    }
}
