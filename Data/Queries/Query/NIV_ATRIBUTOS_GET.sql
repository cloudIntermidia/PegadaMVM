-- Opcoes de um nivel que tem produto (NivelRepository.GetNivel do PegadaMV). Cascata = um EXISTS por
-- nivel anterior com selecao, montado no NivelService.
SELECT DISTINCT PLA.CodNivel AS CodNivel, PNA.CodAtributo AS CodAtributo,
       CASE WHEN NI.Descricao IS NULL THEN PNA.Descricao ELSE NI.Descricao END AS Descricao, N.Ordem AS Ordem
FROM TBT_PRODUTO P
INNER JOIN TBT_NIVEL_PRODUTO PLA ON P.CodProduto = PLA.CodProduto AND PLA.IndAtivo = 1
INNER JOIN TBT_NIVEL N ON PLA.CodNivel = N.CodNivel
INNER JOIN TBT_NIVEL_ATRIBUTO PNA ON PNA.CodAtributo = PLA.CodAtributo AND N.CodNivel = PNA.CodNivel
LEFT JOIN TBT_NIVEL_IDIOMA NI ON NI.CodNivel = PNA.CodAtributo AND NI.Nivel = PNA.CodNivel AND NI.CodIdioma = @CodIdioma
WHERE PLA.CodNivel = @CodNivel
{Cascata}
ORDER BY PNA.Descricao;
