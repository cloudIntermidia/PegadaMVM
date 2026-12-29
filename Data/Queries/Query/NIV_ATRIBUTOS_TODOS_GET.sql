-- Niveis que listam a tabela inteira, com ou sem produto (Colecao, Tipo Catalogo, Cabedal, Forro e
-- Solado, como no PegadaIOS). Com algum nivel anterior selecionado, so o que tem produto na combinacao.
SELECT DISTINCT PNA.CodNivel AS CodNivel, PNA.CodAtributo AS CodAtributo,
       CASE WHEN NI.Descricao IS NULL THEN PNA.Descricao ELSE NI.Descricao END AS Descricao, N.Ordem AS Ordem
FROM TBT_NIVEL N
INNER JOIN TBT_NIVEL_ATRIBUTO PNA ON N.CodNivel = PNA.CodNivel
LEFT JOIN TBT_NIVEL_IDIOMA NI ON NI.CodNivel = PNA.CodAtributo AND NI.Nivel = PNA.CodNivel AND NI.CodIdioma = @CodIdioma
WHERE PNA.CodNivel = @CodNivel
{Cascata}
ORDER BY {Ordem};
