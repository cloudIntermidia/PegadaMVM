-- O servidor recebe so o primeiro endereco, que e o principal.
SELECT E.CodPessoaCliente, IFNULL(E.SeqEndereco, 0) AS SeqEndereco, E.UF, E.Cidade, E.Endereco, E.Numero,
       E.Complemento, E.Bairro, E.CEP, M.CodMunicipio
FROM TBT_ENDERECO_CLIENTE E
LEFT JOIN TBT_MUNICIPIO M ON M.NomeMunicipio = E.Cidade
WHERE E.CodPessoaCliente = @CodPessoaCliente
LIMIT 1;
