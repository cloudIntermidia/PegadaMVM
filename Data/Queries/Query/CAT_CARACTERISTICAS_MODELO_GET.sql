-- Diferenciais do modelo no idioma do app, sem idioma definido (-1) ou sem idioma cadastrado.
-- O CAST e o CROSS JOIN fazem o SQLite usar a chave primaria: comparar como numero leria a
-- TBT_CARACTERISTICA inteira (mais de 1 GB de imagens).
SELECT C.CodCaracteristica AS CodCaracteristica, C.Imagem AS Imagem
FROM TBT_MODELO_CARACTERISTICA MC
CROSS JOIN TBT_CARACTERISTICA C ON C.CodCaracteristica = CAST(MC.CodCaracteristica AS TEXT)
WHERE MC.CodModelo = @CodModelo
  AND (C.CodIdioma = @CodIdioma OR C.CodIdioma = '-1' OR IFNULL(C.CodIdioma, '') = '')
ORDER BY MC.rowid;
