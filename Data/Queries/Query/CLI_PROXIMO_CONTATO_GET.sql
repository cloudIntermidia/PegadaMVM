SELECT IFNULL(MAX(CAST(SeqContato AS INTEGER)), 0) + 1 FROM TBT_CONTATO WHERE CodPessoaCliente = @CodPessoaCliente;
