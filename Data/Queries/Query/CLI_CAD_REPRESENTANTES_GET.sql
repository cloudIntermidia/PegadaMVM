-- O preposto so cadastra em nome dele mesmo; o representante escolhe entre os prepostos dele.
SELECT DISTINCT P.CodPessoa AS Codigo, P.CodPessoa || ' - ' || P.Nome AS Descricao
FROM TBT_PESSOA P
WHERE (@CodTipoPessoa = '3' AND P.CodPessoa = @CodPessoa)
   OR (@CodTipoPessoa <> '3' AND P.CodPessoa IN (SELECT MC.CodPessoaVendedor FROM TBT_MARCA_CLIENTE MC WHERE MC.CodPessoaRepresentante = @CodPessoa))
ORDER BY P.Nome;
