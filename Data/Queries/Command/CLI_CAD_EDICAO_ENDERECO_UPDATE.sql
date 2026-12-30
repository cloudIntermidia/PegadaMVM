UPDATE TBT_ENDERECO_CLIENTE
SET UF = @UF, Cidade = @Cidade, Telefone = @Telefone, Fax = @Fax
WHERE CodPessoaCliente = @CodPessoaCliente AND IndPrincipal = 1;
