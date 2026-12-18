using Humanizer;
using Newtonsoft.Json;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();

var order = new Order(42, "Contoso Coffee Beans", 3, DateTime.UtcNow.AddHours(-5));

Log.Information("Order {Id} for {Quantity} x {Product} placed {When}",
    order.Id, order.Quantity, order.Product, order.PlacedAt.Humanize());

Console.WriteLine(JsonConvert.SerializeObject(order, Formatting.Indented));

record Order(int Id, string Product, int Quantity, DateTime PlacedAt);
