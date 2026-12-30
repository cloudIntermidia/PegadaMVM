-- COMBO_GRUPO_CLIENTES_PEDIDO do PegadaMV: grupos dos clientes da carteira do usuario.
SELECT GC.CodGrupoCliente AS Codigo, GC.Descricao
  FROM TBT_GRUPO_CLIENTE GC
       INNER JOIN TBT_CLIENTE C ON C.CodGrupoCliente = GC.CodGrupoCliente
       INNER JOIN TBT_SITUACAO_CLIENTE SC ON SC.CodSituacaoCliente = C.CodSituacaoCliente
       INNER JOIN TBT_CLASSE_RISCO CR ON CR.CodClasseRisco = C.CodClasseRisco
 WHERE EXISTS (SELECT 1 FROM TBT_MARCA_CLIENTE MC
                WHERE MC.CodPessoaCliente = C.CodPessoaCliente
                  AND ((@CodTipoPessoa = '3' AND MC.CodPessoaVendedor = @CodPessoa) OR MC.CodPessoaRepresentante = @CodPessoa))
 GROUP BY GC.CodGrupoCliente
 ORDER BY GC.Descricao;
