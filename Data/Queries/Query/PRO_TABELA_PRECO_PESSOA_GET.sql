-- Regra de tabela de preco do PegadaMV (PRO_TABELA_PRECO_PESSOA_GET / AtendimentoUtility
-- .BuscarTabelasDePrecoPorPessoa): tabelas de preco vinculadas em TBT_PESSOA_TABELA_PRECO.
--
-- Prioridade do CLIENTE resolvida DENTRO da query (uma unica ida ao banco): se o cliente tem
-- QUALQUER tabela vinculada, usa as dele; senao usa as do VENDEDOR/representante. O filtro e
-- sempre "PTP.CodPessoa = <uma pessoa>", nunca um OR aberto - assim nao ha produto cartesiano
-- (a versao antiga, com a sentinela menos-um dentro de um OR, multiplicava cada tabela pelo
-- numero de pessoas vinculadas quando os dois parametros caiam na sentinela, trazendo
-- centenas de linhas repetidas).
--
-- So tabelas ativas (IndAtivo = 1) e vigentes hoje, sem repeticao, ordenadas por descricao.
SELECT DISTINCT
    TP.CodTabelaPreco,
    TP.Descricao
FROM TBT_TABELA_PRECO TP
INNER JOIN TBT_PESSOA_TABELA_PRECO PTP ON PTP.CodTabelaPreco = TP.CodTabelaPreco
WHERE TP.IndAtivo = 1
  AND date(TP.InicioVigencia) <= date('now')
  AND date(TP.FinalVigencia) >= date('now')
  AND PTP.CodPessoa = (
        CASE
            WHEN EXISTS (SELECT 1 FROM TBT_PESSOA_TABELA_PRECO WHERE CodPessoa = @CodPessoaCliente)
                THEN @CodPessoaCliente
            ELSE @CodPessoaVendedor
        END
      )
ORDER BY TP.Descricao;
