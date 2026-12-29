SELECT M.Titulo, M.Descricao, UPPER(M.TipoArquivo) AS TipoArquivo, TM.Descricao AS TipoMarketing,
       M.CodMarketing || '.' || CASE WHEN M.TipoArquivo = 'IMG' THEN 'jpg' WHEN M.TipoArquivo IN ('VID', 'MOV') THEN 'mp4' ELSE LOWER(M.TipoArquivo) END AS NomeArquivo
FROM TBT_MARKETING M
JOIN TBT_TIPO_MARKETING TM ON TM.CodTipoMarketing = M.CodTipoMarketing
WHERE M.IndAtivo = 1
ORDER BY NomeArquivo;
