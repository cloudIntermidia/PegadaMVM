-- Situacao 50 = em digitacao: ainda nao transmitido. Entra inativo e sem credito, liberado so pelo ERP.
INSERT INTO TBT_CLIENTE
	(CodPessoaCliente, RazaoSocial, NomeFantasia, CNPJ, CodGrupoCliente, CodSituacaoCliente, Email, EmailNFE,
	 Telefone1, InscricaoEstadual, DataCadastro, CodClasseRisco, IndFatParcial, IndFatAntecipado, IntFatAntecipado,
	 CodCondicaoPagamento, CodClienteCobranca, UsaClasseRisco, CreditoLiberado, IndAtivo, PermiteAjustePreco, Markup,
	 IndBloqueioPedido, IndBloqueioFaturamento, IndBloqueioExpedicao, CodPais, Suframa, DataValidadeSuframa,
	 CodigoBanco, NomeBanco, CodigoAgencia, DigitoAgencia, ContaCorrente, DigitoConta, NomeTitularConta, TipoChavePix, ChavePix,
	 Homepage, IndFaturaContaOrdem)
VALUES
	(@CodPessoaCliente, @RazaoSocial, @NomeFantasia, @Cnpj, @CodGrupoCliente, '50', @EmailNFE, @EmailNFE,
	 @Telefone, @InscricaoEstadual, @DataCadastro, @CodClasseRisco, @IndFatParcial, @IndFatAntecipado, @IndFatAntecipado,
	 @CodCondicaoPagamento, @CodClienteCobranca, 0, 0, 0, 0, 0,
	 0, 0, 0, @CodPais, @Suframa, @DataValidadeSuframa,
	 @CodigoBanco, @NomeBanco, @CodigoAgencia, @DigitoAgencia, @ContaCorrente, @DigitoConta, @NomeTitularConta, @TipoChavePix, @ChavePix,
	 @Homepage, @IndFaturaContaOrdem);
