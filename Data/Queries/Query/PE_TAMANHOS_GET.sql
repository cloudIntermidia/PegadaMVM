-- Tamanhos das grades que o produto tem em estoque, em portugues e no pais do cliente.
SELECT DG.CodGrade, DG.CodDerivacao, D.Descricao, IFNULL(DP.DescricaoDerivacao, D.Descricao) AS DescricaoPais
FROM TBT_DERIVACAO_GRADE DG
INNER JOIN TBT_DERIVACAO D ON D.CodDerivacao = DG.CodDerivacao
LEFT JOIN TBT_DERIVACAO_PAIS DP ON DP.CodDerivacao = D.CodDerivacao AND DP.CodPais = @CodPais
WHERE DG.CodGrade IN (SELECT IPE.CodGrade FROM TBT_ITEM_PRONTA_ENTREGA IPE WHERE IPE.CodProduto = @CodProduto);
