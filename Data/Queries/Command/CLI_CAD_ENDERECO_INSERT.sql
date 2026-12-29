INSERT INTO TBT_ENDERECO_CLIENTE
	(CodPessoaCliente, SeqEndereco, UF, Cidade, Endereco, Numero, Complemento, Bairro, Telefone, CEP,
	 IndComercial, IndResidencial, IndCobranca, IndEntrega, IndContato, IndPrincipal)
VALUES
	(@CodPessoaCliente, @SeqEndereco, @UF, @Cidade, @Endereco, @Numero, @Complemento, @Bairro, @Telefone, @CEP,
	 0, 0, @IndCobranca, 0, 0, @IndPrincipal);
