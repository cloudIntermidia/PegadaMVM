SELECT IFNULL(NULLIF(CodPais, ''), '1') FROM TBT_CLIENTE WHERE CodPessoaCliente = @CodPessoaCliente;
