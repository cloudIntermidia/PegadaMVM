SELECT Endereco, Bairro, Cidade, UF, Telefone FROM TBT_ENDERECO_CLIENTE WHERE CodPessoaCliente = @CodPessoaCliente AND IndPrincipal = 1 LIMIT 1;
