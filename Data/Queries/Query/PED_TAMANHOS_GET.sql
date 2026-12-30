-- Nome dos tamanhos da DistribuicaoGrade; sem traducao para o pais do cliente fica em branco, como no PegadaIOS.
SELECT D.CodDerivacao,
       CASE WHEN @CodPais = '1' THEN D.Descricao ELSE IFNULL(DP.DescricaoDerivacao, ' ') END AS Descricao,
       CASE WHEN @CodPais <> '1' THEN D.Descricao END AS DescricaoOriginal
  FROM TBT_DERIVACAO D
       LEFT JOIN TBT_DERIVACAO_PAIS DP ON DP.CodDerivacao = D.CodDerivacao AND DP.CodPais = @CodPais
 WHERE D.CodDerivacao IN ({Codigos});
