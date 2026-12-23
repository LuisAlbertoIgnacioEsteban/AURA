using System.Text.Json;

public class Pedido
{
    public int Id { get; set; }
    public string Cliente { get; set; } = string.Empty;
    public string Pieza { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal Precio { get; set; }
    public int TallerId { get; set; }
    public JsonDocument? CustomFields { get; set; }
}