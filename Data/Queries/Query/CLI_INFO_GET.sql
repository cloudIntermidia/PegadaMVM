-- PRO_CLIENTE_INFO_GET do PegadaMV: popup "Informacoes" do cliente, com as mesmas origens do PegadaIOS.
SELECT c.CodPessoaCliente,
       c.RazaoSocial,
       c.NomeFantasia,
       c.CNPJ,
       c.CodSituacaoCliente,
       c.Contato,
       c.Telefone1,
       c.Telefone2,
       c.Email,
       c.EmailNFE,
       c.InscricaoEstadual,
       c.UsaClasseRisco,
       c.CreditoLiberado,
       CR.Descricao AS DescricaoClasseRisco,
       c.LimiteCredito,
       c.LimiteCreditoGrupo,
       c.LimiteTotal,
       c.LimiteFaturamento,
       c.UltimaAtualizacao,
       (SELECT GC.Descricao
          FROM TBT_GRUPO_CLIENTE GC
         WHERE GC.CodGrupoCliente = c.CodGrupoCliente
         LIMIT 1) AS Rede,
       (SELECT P.Nome
          FROM TBT_PESSOA P
         WHERE EXISTS (SELECT 1 FROM TBT_USUARIO U WHERE P.CodPessoa = U.CodPessoa)
           AND P.CodPessoa IN (SELECT MC.CodPessoaRepresentante
                                 FROM TBT_MARCA_CLIENTE MC
                                WHERE MC.CodPessoaCliente = c.CodPessoaCliente)
         ORDER BY P.rowid DESC
         LIMIT 1) AS Representante,
       E.Endereco,
       E.Complemento,
       E.Bairro,
       E.Cidade,
       E.UF,
       E.CEP
  FROM TBT_CLIENTE c
       LEFT JOIN TBT_CLASSE_RISCO CR ON CR.CodClasseRisco = c.CodClasseRisco
       LEFT JOIN TBT_ENDERECO_CLIENTE E ON E.rowid = (SELECT E2.rowid
                                                        FROM TBT_ENDERECO_CLIENTE E2
                                                       WHERE E2.CodPessoaCliente = c.CodPessoaCliente
                                                       LIMIT 1)
 WHERE c.CodPessoaCliente = @CodPessoaCliente
 LIMIT 1;
