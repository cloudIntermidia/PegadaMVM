-- COMBO_SITUACAO_PEDIDO do PegadaMV: situacoes que existem nos pedidos e carrinhos dos clientes do usuario, dentro do que ja
-- esta filtrado. Aqui nota, referencia e numero sao exatos.
SELECT DISTINCT P.CodSituacaoPedido AS Codigo, S.Descricao
  FROM (
        SELECT P.CodSituacaoPedido, P.CodPessoaCliente
          FROM TBT_PEDIDO P
         WHERE (@NotaFiscal IS NULL OR EXISTS (SELECT 1 FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido AND I.NumeroNF = @NotaFiscal))
           AND (@Referencia IS NULL OR EXISTS (SELECT 1 FROM TBT_ITEM_PEDIDO I WHERE I.CodPedido = P.CodPedido AND I.CodProduto = @Referencia))
           AND (@CodPessoaVendedor IS NULL OR P.CodPessoaRepresentante = @CodPessoaVendedor OR P.CodPessoaPreposto = @CodPessoaVendedor)
         UNION
        SELECT P.CodSituacaoPedido, P.CodPessoaCliente
          FROM TBT_CARRINHO P
         WHERE (@Referencia IS NULL OR EXISTS (SELECT 1 FROM TBT_ITEM_CARRINHO I WHERE I.CodCarrinho = P.CodCarrinho AND I.CodProduto = @Referencia))
           AND (@CodPessoaVendedor IS NULL OR P.CodPessoaRepresentante = @CodPessoaVendedor OR P.CodPessoaPreposto = @CodPessoaVendedor)
           AND NOT EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodCarrinho = P.CodCarrinho)
           AND NOT EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodPedido = P.CodPedido)
       ) P
       LEFT JOIN TBT_SITUACAO_PEDIDO S ON S.CodSituacaoPedido = P.CodSituacaoPedido
       LEFT JOIN TBT_CLIENTE C ON C.CodPessoaCliente = P.CodPessoaCliente
 WHERE ((@CodTipoPessoa <> '1' AND EXISTS (SELECT 1 FROM TBT_MARCA_CLIENTE MC
                                            WHERE MC.CodPessoaCliente = P.CodPessoaCliente
                                              AND (MC.CodPessoaRepresentante = @CodPessoa OR MC.CodPessoaVendedor = @CodPessoa)))
        OR (@CodTipoPessoa = '1' AND EXISTS (SELECT 1 FROM TBT_GERENTE_VENDEDOR GV
                                                    INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaRepresentante = GV.CodPessoaRepresentante
                                              WHERE MC.CodPessoaCliente = P.CodPessoaCliente AND GV.CodPessoaGerente = @CodPessoa)))
   AND (@CodPessoaCliente IS NULL OR P.CodPessoaCliente = @CodPessoaCliente)
   AND (@CodGrupoCliente IS NULL OR C.CodGrupoCliente = @CodGrupoCliente)
 ORDER BY P.CodSituacaoPedido, S.Descricao;
