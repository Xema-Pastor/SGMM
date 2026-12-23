namespace SGMM.Persistence.Tests;

/// <summary>Los mapas de ejemplo de <c>samples/</c> se abren completos y sin avisos.</summary>
public class MuestrasTests
{
    private static string Ruta(string nombre) => Path.Combine(AppContext.BaseDirectory, "Muestras", nombre);

    [Theory]
    [InlineData("ejemplo.tmm", 30)]
    [InlineData("rendimiento-500-nodos.tmm", 500)]
    public void Load_MapaDeEjemplo_SeAbreSinAvisosConTodosSusNodos(string nombre, int nodos)
    {
        var resultado = TmmFile.Load(Ruta(nombre));

        Assert.Empty(resultado.Warnings);
        Assert.Equal(nodos, resultado.Document.Map.Nodes.Count);
    }

    [Theory]
    [InlineData("ejemplo.tmm")]
    [InlineData("rendimiento-500-nodos.tmm")]
    public void Load_MapaDeEjemplo_LosNodosTienenPosicionesDistintas(string nombre)
    {
        var mapa = TmmFile.Load(Ruta(nombre)).Document.Map;

        Assert.Equal(mapa.Nodes.Count, mapa.Nodes.Select(n => n.Position).Distinct().Count());
    }
}
