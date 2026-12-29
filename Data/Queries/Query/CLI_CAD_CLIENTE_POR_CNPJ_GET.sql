SELECT CodPessoaCliente AS Codigo, RazaoSocial AS Descricao FROM TBT_CLIENTE WHERE CNPJ = @Cnpj LIMIT 1;
