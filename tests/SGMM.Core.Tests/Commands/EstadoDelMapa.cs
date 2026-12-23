using SGMM.Core.Model;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

/// <summary>Texto canónico con todo el estado de un mapa, para comprobar que deshacer lo deja igual.</summary>
internal static class EstadoDelMapa
{
    public static string De(MindMap mapa) => DescripcionDeMapa.Describir(mapa.ToSnapshot());
}
