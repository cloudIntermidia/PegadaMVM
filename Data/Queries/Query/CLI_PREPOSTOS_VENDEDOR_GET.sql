SELECT DISTINCT P.CodPessoa AS Codigo, P.CodPessoa || ' - ' || P.Nome AS Descricao
FROM TBT_PESSOA P
INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaVendedor = P.CodPessoa
WHERE P.CodPessoa = @CodPessoaVendedor
ORDER BY P.Nome;
