-- PRO_CLIENTES_GET do PegadaMV para um cliente so. Fora da carteira do usuario ele aparece, mas nao pode ser editado.
SELECT C.CodPessoaCliente,
       C.RazaoSocial,
       C.NomeFantasia,
       C.CNPJ,
       C.CodSituacaoCliente,
       C.CodGrupoCliente,
       C.Telefone1,
       C.Email,
       C.EmailNFE,
       C.InscricaoEstadual,
       IFNULL(C.LimiteCredito, 0) AS LimiteCredito,
       IFNULL(C.LimiteTotal, IFNULL(C.LimiteCreditoTotal, 0)) AS LimiteTotal,
       IFNULL(C.LimiteCreditoGrupo, 0) AS LimiteCreditoGrupo,
       IFNULL(C.LimiteFaturamento, 0) AS LimiteFaturamento,
       C.CodClasseRisco,
       CR.Descricao AS ClasseRisco,
       C.CodCondicaoPagamento,
       CP.Descricao AS CondicaoPagamento,
       GC.Descricao AS Rede,
       C.Suframa,
       NULLIF(C.DataValidadeSuframa, '') AS DataValidadeSuframa,
       C.Homepage,
       C.CodigoBanco,
       C.NomeBanco,
       C.CodigoAgencia,
       C.DigitoAgencia,
       C.ContaCorrente,
       C.DigitoConta,
       C.NomeTitularConta,
       C.TipoChavePix,
       C.ChavePix,
       C.CodClienteEntrega,
       C.CodClienteCobranca,
       RTRIM(C.CodPais) AS CodPais,
       (SELECT RTRIM(PS.Descricao) FROM TBT_PAIS PS WHERE RTRIM(PS.CodPais) = RTRIM(C.CodPais) LIMIT 1) AS Pais,
       CAST(IFNULL(C.IndFaturaContaOrdem, 0) AS INTEGER) = 1 AS FaturaContaOrdem,
       IFNULL(C.IndFatParcial, 0) = 1 AS FaturamentoParcial,
       CAST(IFNULL(NULLIF(C.IntFatAntecipado, ''), IFNULL(C.IndFatAntecipado, 0)) AS INTEGER) = 1 AS FaturamentoAntecipado,
       IFNULL(C.CompraPrecoLiquido, 0) AS PrecoLiquido,
       IFNULL(C.IndAtivo, 0) AS Ativo,
       IFNULL(CR.PermiteDigitacao, 0) AS PermiteDigitacao,
       IFNULL(C.CreditoLiberado, 0) AS CreditoLiberado,
       (SELECT P.Nome
          FROM TBT_PESSOA P
         WHERE EXISTS (SELECT 1 FROM TBT_USUARIO U WHERE P.CodPessoa = U.CodPessoa)
           AND P.CodPessoa IN (SELECT MC.CodPessoaRepresentante FROM TBT_MARCA_CLIENTE MC WHERE MC.CodPessoaCliente = C.CodPessoaCliente)
         LIMIT 1) AS Representante,
       (SELECT MC.CodPessoaVendedor FROM TBT_MARCA_CLIENTE MC WHERE MC.CodPessoaCliente = C.CodPessoaCliente LIMIT 1) AS CodPessoaVendedor,
       CASE WHEN @CodTipoPessoa <> '1'
            THEN EXISTS (SELECT 1 FROM TBT_MARCA_CLIENTE MC
                          WHERE MC.CodPessoaCliente = C.CodPessoaCliente AND MC.CodMarca = @CodMarca
                            AND (MC.CodPessoaRepresentante = @CodPessoa OR MC.CodPessoaVendedor = @CodPessoa))
            ELSE EXISTS (SELECT 1 FROM TBT_GERENTE_VENDEDOR GV
                         INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaRepresentante = GV.CodPessoaRepresentante
                          WHERE MC.CodPessoaCliente = C.CodPessoaCliente AND MC.CodMarca = @CodMarca AND GV.CodPessoaGerente = @CodPessoa)
       END AS NaCarteira
FROM TBT_CLIENTE C
INNER JOIN TBT_PESSOA P ON P.CodPessoa = C.CodPessoaCliente
LEFT JOIN TBT_CLASSE_RISCO CR ON CR.CodClasseRisco = C.CodClasseRisco
LEFT JOIN TBT_CONDICAO_PAGAMENTO CP ON CP.CodCondicaoPagamento = C.CodCondicaoPagamento
LEFT JOIN TBT_GRUPO_CLIENTE GC ON GC.CodGrupoCliente = C.CodGrupoCliente
WHERE C.CodPessoaCliente = @CodPessoaCliente
LIMIT 1;
