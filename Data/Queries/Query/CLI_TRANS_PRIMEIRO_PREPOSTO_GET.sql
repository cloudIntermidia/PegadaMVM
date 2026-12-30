SELECT DISTINCT P.CodPessoa AS Codigo, P.Nome AS Descricao
FROM TBT_PESSOA P
JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaVendedor = P.CodPessoa
WHERE MC.CodPessoaRepresentante = @CodPessoa
ORDER BY P.Nome
LIMIT 1;
