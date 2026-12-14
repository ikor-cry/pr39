using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace pr39
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly HttpClient client = new()
        {
            BaseAddress = new Uri("http://localhost:5000"),
            Timeout = TimeSpan.FromSeconds(10)
        };
        public MainWindow()
        {
            InitializeComponent();
            client.DefaultRequestHeaders.Add("X-Student-Id", "student25");
        }
        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCategoriesAsync();
            await LoadEquipmentAsync("api/equipment");
        }


        private async Task LoadEquipmentAsync(string url)
        {
            try
            {
                StatusText.Text = "Загрузка...";
                using var response = await client.GetAsync(url);
                string rawJson = await response.Content.ReadAsStringAsync();

                // Покажет сырой ответ от сервера, чтобы сразу увидеть причину
                MessageBox.Show($"Код: {(int)response.StatusCode}\nОтвет: {rawJson}", "Ответ сервера");

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<ApiResponse<List<Equipment>>>(rawJson, options);

                if (result?.Success == true && result.Data != null)
                {
                    EquipmentGrid.ItemsSource = result.Data;
                    StatusText.Text = $"Получено записей: {result.Data.Count}";
                }
                else
                {
                    StatusText.Text = result?.Message ?? "Ошибка ответа";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка подключения");
                StatusText.Text = "Ошибка получения данных";
            }
        }



        private async Task LoadCategoriesAsync()
        {
            try
            {
                using var response = await client.GetAsync("api/categories");
                var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<string>>>();

                if (result?.Success == true && result.Data != null)
                {
                    CategoryBox.ItemsSource = result.Data;
                    if (result.Data.Count > 0)
                        CategoryBox.SelectedIndex = 0;
                }
            }
            catch
            {
                StatusText.Text = "Не удалось загрузить категории";
            }
        }

        private async void All_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                StatusText.Text = "Загрузка...";

                using var response = await client.GetAsync("api/equipment");

                var result = await response.Content
                    .ReadFromJsonAsync<ApiResponse<List<Equipment>>>();

      
                if (result?.Success == true &&
                    result.Data != null)
                {
          
                    EquipmentGrid.ItemsSource = result.Data;

                    StatusText.Text = $"Получено записей: {result.Data.Count}";
                }
                else
                {
            
                    StatusText.Text = $"{result.Message}";
                }
            }
            catch
            {
       
                StatusText.Text = "Ошибка получения данных";
            }
        }


        private async void Available_Click(object sender, RoutedEventArgs e)
        {
            await LoadEquipmentAsync("api/equipment/available");
        }

        private async void Rented_Click(object sender, RoutedEventArgs e)
        {
            await LoadEquipmentAsync("api/equipment/rented");
        }

        private async void Search_Click(object sender, RoutedEventArgs e)
        {
            if (CategoryBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите категорию из списка.");
                return;
            }

            string category = Uri.EscapeDataString(CategoryBox.SelectedItem.ToString()!);
            await LoadEquipmentAsync($"api/equipment/search?category={category}");
        }

        private async void Filter_Click(object sender, RoutedEventArgs e)
        {
            if (!decimal.TryParse(PriceBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price) || price < 0)
            {
                MessageBox.Show("Введите корректную цену.");
                return;
            }

            string value = price.ToString(CultureInfo.InvariantCulture);
            await LoadEquipmentAsync($"api/equipment/filter?maxPrice={value}");
        }


        private async void Details_Click(object sender, RoutedEventArgs e)
        {
            if (EquipmentGrid.SelectedItem is not Equipment selected)
            {
                MessageBox.Show("Выберите устройство в таблице.");
                return;
            }

            try
            {
                using var response = await client.GetAsync($"api/equipment/{selected.Id}");
                var result = await response.Content.ReadFromJsonAsync<ApiResponse<Equipment>>();

                if (result?.Success == true && result.Data != null)
                {
                    var item = result.Data;
                    string rentInfo = item.IsRented
                        ? $"В аренде (Клиент: {item.Renter}, Срок: {item.RentalDays} дн.)"
                        : "Свободно";

                    string info = $"Название: {item.Title}\n" +
                                  $"Категория: {item.Category}\n" +
                                  $"Серийный №: {item.SerialNumber}\n" +
                                  $"Цена: {item.PricePerDay} ₽/сутки\n" +
                                  $"Статус: {rentInfo}\n" +
                                  $"Описание: {item.Description}";

                    MessageBox.Show(info, "Карточка оборудования");
                }
                else
                {
                    MessageBox.Show(result?.Message ?? "Запись не найдена", "Ошибка");
                }
            }
            catch
            {
                MessageBox.Show("Ошибка при обращении к серверу.", "Ошибка сети");
            }
        }


        private async void Health_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using var response = await client.GetAsync("api/health");
                var result = await response.Content.ReadFromJsonAsync<ApiResponse<JsonElement>>();

                if (result?.Success == true)
                {
                    string mode = result.Data.TryGetProperty("storageMode", out var prop) ? prop.GetString() ?? "" : "";
                    ServerStatusText.Text = $"● Сервер доступен ({mode})";
                }
                else
                {
                    ServerStatusText.Text = "● Ошибка сервера";
                }
            }
            catch
            {
                ServerStatusText.Text = "● Сервер недоступен";
            }
        }
    }
}