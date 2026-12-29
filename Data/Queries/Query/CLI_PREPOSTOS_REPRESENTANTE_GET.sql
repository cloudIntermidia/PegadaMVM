SELECT DISTINCT P.CodPessoa AS Codigo, P.CodPessoa || ' - ' || P.Nome AS Descricao
FROM TBT_PESSOA P
INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaVendedor = P.CodPessoa
WHERE MC.CodPessoaRepresentante = @CodPessoaVendedor AND IFNULL(MC.IndAtivo, 1) = 1
ORDER BY P.Nome;
