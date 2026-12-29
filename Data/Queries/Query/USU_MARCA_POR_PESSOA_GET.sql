SELECT CodMarca FROM TBT_MARCA_CLIENTE
WHERE CodPessoaRepresentante = @CodPessoa OR CodPessoaVendedor = @CodPessoa
LIMIT 1;
