SELECT CodPessoaCliente AS Codigo, RazaoSocial || ' - ' || IFNULL(CNPJ, '') AS Descricao FROM TBT_CLIENTE WHERE CodPessoaCliente = @CodPessoaCliente;
