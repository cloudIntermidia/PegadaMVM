SELECT P.Nome, P.CodTipoPessoa, P.CodPessoaAFV, IFNULL(P.ID, 0) AS IdPessoa,
       C.CodPessoaCliente, C.RazaoSocial, C.NomeFantasia, C.CNPJ, C.CodGrupoCliente, C.CodCategoriaCliente, C.Contato,
       C.Telefone1, C.Telefone2, C.Email, C.EmailNFE, C.InscricaoEstadual,
       IFNULL(NULLIF(C.IntFatAntecipado, ''), C.IndFatAntecipado) AS IndFatAntecipado, C.IndFatParcial,
       C.Suframa, C.DataValidadeSuframa, C.DiasFatAntecipado, C.CodClasseRisco, C.CodCondicaoPagamento, C.DataCadastro,
       RTRIM(C.CodPais) AS CodPais, C.CodigoBanco, C.CodigoAgencia, C.DigitoAgencia, C.ContaCorrente, C.DigitoConta,
       C.NomeTitularConta, C.NomeBanco, C.TipoChavePix, C.ChavePix
FROM TBT_CLIENTE C
JOIN TBT_PESSOA P ON P.CodPessoa = C.CodPessoaCliente
WHERE C.CodPessoaCliente = @CodPessoaCliente;
