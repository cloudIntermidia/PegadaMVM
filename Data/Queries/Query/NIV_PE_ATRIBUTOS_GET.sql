-- Segmento, Linha e Estilo da Pronta Entrega: so opcoes de produto com item de pronta entrega. O CROSS JOIN parte dos
-- produtos em estoque, bem menos que o catalogo.
SELECT DISTINCT PNA.CodNivel, PNA.CodAtributo,
       CASE WHEN NI.Descricao IS NULL THEN PNA.Descricao ELSE NI.Descricao END AS Descricao
FROM (SELECT DISTINCT IPE.CodProduto FROM TBT_ITEM_PRONTA_ENTREGA IPE WHERE IPE.CodProduto > '' {Estoque}) E
CROSS JOIN TBT_NIVEL_PRODUTO PLA ON PLA.CodProduto = E.CodProduto AND PLA.CodNivel = @CodNivel AND PLA.IndAtivo = 1
INNER JOIN TBT_NIVEL_ATRIBUTO PNA ON PNA.CodNivel = PLA.CodNivel AND PNA.CodAtributo = PLA.CodAtributo
LEFT JOIN TBT_NIVEL_IDIOMA NI ON NI.CodNivel = PNA.CodAtributo AND NI.Nivel = PNA.CodNivel AND NI.CodIdioma = @CodIdioma AND @CodIdioma <> 'pt'
WHERE 1 = 1 {Cascata}
ORDER BY 3;
