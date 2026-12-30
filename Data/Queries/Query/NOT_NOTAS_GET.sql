-- Notas fiscais (PRO_NOTAFISCAL_GET e PRO_NOTAFISCAL_ALL_GET do PegadaMV), na ordem de gravacao.
SELECT NF.DataEmissao,
       NF.CodEmpresa,
       NF.NumeroNF,
       NF.SerieNF,
       NF.CodFilial,
       C.RazaoSocial AS Cliente,
       C.CNPJ,
       S.Descricao AS Situacao,
       NF.QtdTotal,
       NF.ValorTotal
  FROM TBT_NOTA_FISCAL NF
       LEFT JOIN TBT_SITUACAO_NOTA_FISCAL S ON S.CodSituacaoNotaFiscal = NF.CodSituacaoNotaFiscal
       LEFT JOIN TBT_CLIENTE C ON C.CodPessoaCliente = NF.CodPessoaCliente
 WHERE 1 = 1
 {Acesso}
 {Filtros}
 ORDER BY NF.rowid
