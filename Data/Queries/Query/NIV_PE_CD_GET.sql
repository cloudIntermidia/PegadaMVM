-- CD da Pronta Entrega: deposito do estoque (TBT_FABRICA), nao o nivel Fabrica do produto. O filtro e o CD da pessoa ou,
-- com segmento escolhido, o CD que tem produto dele.
SELECT '7' AS CodNivel, F.CodFabrica AS CodAtributo,
       CASE WHEN NI.Descricao IS NULL THEN F.Descricao ELSE NI.Descricao END AS Descricao
FROM TBT_FABRICA F
LEFT JOIN TBT_NIVEL_IDIOMA NI ON NI.CodNivel = F.CodFabrica AND NI.CodIdioma = @CodIdioma AND @CodIdioma <> 'pt'
WHERE {Filtro}
GROUP BY F.CodFabrica;
