using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MusicHub_MVC.Data;

namespace MusicHub_MVC.Infraestrutura;

public sealed class AcessoCurtidas(AppDbContext banco)
{
    private Task<int>? _esquemaPermite;

    public async Task<bool> PermitidoAsync(ClaimsPrincipal usuario)
    {
        if (usuario.IsInRole("Cliente")) return true;
        if (!usuario.IsInRole("Administrador")) return false;

        // A coluna conserva o nome físico para que o mesmo código atenda aos dois esquemas.
        _esquemaPermite ??= banco.Database.SqlQuery<int>($"""
            SELECT CASE WHEN EXISTS (
                SELECT 1 FROM sys.foreign_key_columns c
                JOIN sys.foreign_keys f ON f.object_id = c.constraint_object_id
                WHERE c.parent_object_id = OBJECT_ID(N'dbo.Favorito')
                    AND COL_NAME(c.parent_object_id, c.parent_column_id) = N'IdCliente'
                    AND c.referenced_object_id = OBJECT_ID(N'dbo.Usuario')
                    AND COL_NAME(c.referenced_object_id, c.referenced_column_id) = N'IdUsuario'
                    AND f.is_disabled = 0 AND f.is_not_trusted = 0
            ) THEN 1 ELSE 0 END AS [Value]
            """).SingleAsync();
        return await _esquemaPermite == 1;
    }
}
