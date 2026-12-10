-- Execute no banco do MusicHub com as capas correspondentes em wwwroot/imagens.
-- As sete capas baixadas para uso local vieram da Universal Music Canada (After Hours),
-- da discografia oficial de Djavan (Luz) e do Cover Art Archive (as cinco restantes).
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Capas TABLE (
    Titulo nvarchar(150) NOT NULL,
    Artista nvarchar(150) NOT NULL,
    CaminhoAnterior nvarchar(250) NULL,
    CaminhoNovo nvarchar(250) NOT NULL,
    PRIMARY KEY (Titulo, Artista)
);

INSERT INTO @Capas (Titulo, Artista, CaminhoAnterior, CaminhoNovo)
VALUES
    (N'As Quatro Estações', N'Legião Urbana', N'/img/albuns/quatro-estacoes.jpg', N'/imagens/quatro-estacoes.jpg'),
    (N'After Hours', N'The Weeknd', N'/img/albuns/after-hours.jpg', N'/imagens/after-hours.jpg'),
    (N'Luz', N'Djavan', N'/img/albuns/djavan-luz.jpg', N'/imagens/djavan-luz.jpg'),
    (N'AM', N'Arctic Monkeys', N'/img/albuns/arctic-am.jpg', N'/imagens/arctic-am.jpg'),
    (N'AmarElo', N'Emicida', N'/img/albuns/amarelo.jpg', N'/imagens/amarelo.jpg'),
    (N'Future Nostalgia', N'Dua Lipa', N'/img/albuns/future-nostalgia.jpg', N'/imagens/future-nostalgia.jpg'),
    (N'A Hora É Agora', N'Jorge & Mateus', N'/img/albuns/a-hora-e-agora.jpg', N'/imagens/a-hora-e-agora.jpg'),
    (N'Life of a DON', N'Don Toliver', NULL, N'/imagens/you.png');

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @AlbunsEncontrados TABLE (
        IdAlbum int NOT NULL PRIMARY KEY,
        Titulo nvarchar(150) NOT NULL,
        Artista nvarchar(150) NOT NULL
    );

    INSERT INTO @AlbunsEncontrados (IdAlbum, Titulo, Artista)
    SELECT a.IdAlbum, c.Titulo, c.Artista
    FROM @Capas c
    INNER JOIN dbo.Artista ar WITH (HOLDLOCK) ON ar.Nome = c.Artista
    INNER JOIN dbo.Album a WITH (UPDLOCK, HOLDLOCK)
        ON a.IdArtista = ar.IdArtista AND a.Titulo = c.Titulo;

    IF EXISTS (
        SELECT 1
        FROM @AlbunsEncontrados
        GROUP BY Titulo, Artista
        HAVING COUNT(*) > 1
    )
        THROW 50001, N'Há títulos e artistas duplicados. Confira o cadastro antes de atualizar as capas.', 1;

    DECLARE @Alterados TABLE (IdAlbum int NOT NULL PRIMARY KEY);

    -- Preserva caminhos de capas já personalizadas pela equipe.
    UPDATE a
    SET CaminhoImagem = c.CaminhoNovo
    OUTPUT inserted.IdAlbum INTO @Alterados (IdAlbum)
    FROM dbo.Album a
    INNER JOIN @AlbunsEncontrados e ON e.IdAlbum = a.IdAlbum
    INNER JOIN @Capas c ON c.Titulo = e.Titulo AND c.Artista = e.Artista
    WHERE NULLIF(LTRIM(RTRIM(a.CaminhoImagem)), N'') IS NULL
       OR a.CaminhoImagem = c.CaminhoAnterior;

    SELECT e.IdAlbum, c.Titulo, c.Artista, a.CaminhoImagem,
        CASE
            WHEN e.IdAlbum IS NULL THEN N'Não encontrado'
            WHEN m.IdAlbum IS NOT NULL THEN N'Atualizado'
            WHEN a.CaminhoImagem = c.CaminhoNovo THEN N'Já atualizado'
            ELSE N'Caminho existente preservado'
        END AS Resultado
    FROM @Capas c
    LEFT JOIN @AlbunsEncontrados e ON e.Titulo = c.Titulo AND e.Artista = c.Artista
    LEFT JOIN dbo.Album a ON a.IdAlbum = e.IdAlbum
    LEFT JOIN @Alterados m ON m.IdAlbum = e.IdAlbum
    ORDER BY c.Artista, c.Titulo;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
