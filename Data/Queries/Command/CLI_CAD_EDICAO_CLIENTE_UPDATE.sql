UPDATE TBT_CLIENTE
SET NomeFantasia = @NomeFantasia, Email = @EmailNFE, EmailNFE = @EmailNFE, Telefone1 = @Telefone, Telefone2 = @Fax,
    IntFatAntecipado = @IndFatAntecipado, IndFatAntecipado = @IndFatAntecipado, IndFatParcial = @IndFatParcial,
    CodCondicaoPagamento = @CodCondicaoPagamento, CodSituacaoCliente = '50',
    CodigoBanco = @CodigoBanco, NomeBanco = @NomeBanco, CodigoAgencia = @CodigoAgencia, DigitoAgencia = @DigitoAgencia,
    ContaCorrente = @ContaCorrente, DigitoConta = @DigitoConta, NomeTitularConta = @NomeTitularConta,
    TipoChavePix = @TipoChavePix, ChavePix = @ChavePix
WHERE CodPessoaCliente = @CodPessoaCliente;
