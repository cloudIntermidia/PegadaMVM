-- Descricao de cada tamanho, em portugues e no pais do cliente.
SELECT D.CodDerivacao, D.Descricao, IFNULL(DP.DescricaoDerivacao, D.Descricao) AS DescricaoPais
FROM TBT_DERIVACAO D
LEFT JOIN TBT_DERIVACAO_PAIS DP ON DP.CodDerivacao = D.CodDerivacao AND DP.CodPais = @CodPais;
