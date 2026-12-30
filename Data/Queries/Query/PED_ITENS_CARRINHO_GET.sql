-- PRO_ITEM_PEDIDO_TELA do PegadaMV, parte dos carrinhos. Produto fora do cadastro: o modelo e o primeiro trecho do codigo.
SELECT I.CodItemCarrinho AS CodItemPedido,
       I.CodProduto,
       CASE WHEN P.CodModelo IS NOT NULL THEN P.CodModelo
            WHEN instr(I.CodProduto, '-') > 0 THEN substr(I.CodProduto, 1, instr(I.CodProduto, '-') - 1)
            ELSE I.CodProduto END AS CodModelo,
       P.DescricaoCompleta AS Descricao,
       P.CodModelo IS NULL AS SemProduto,
       P.CodMarca,
       CASE WHEN P.PossuiFoto = 1 THEN P.CodProdutoFoto ELSE MOD.CodProdutoFoto END AS CodProdutoFoto,
       CAST(IFNULL(I.QtdCaixa, 0) AS INTEGER) AS QtdCaixa,
       CAST(IFNULL(I.QtdTotal, 0) AS INTEGER) AS QtdTotal,
       I.ValorUnitario,
       I.ValorUnitarioLiquido,
       I.ValorUnitario * (I.QtdTotal * I.QtdCaixa) AS ValorTotal,
       I.ValorUnitarioLiquido * (I.QtdTotal * I.QtdCaixa) AS ValorTotalLiquido,
       (SELECT SP.Descricao FROM TBT_SITUACAO_PEDIDO SP WHERE SP.CodSituacaoPedido = C.CodSituacaoPedido) AS SituacaoItem,
       (SELECT F.Descricao FROM TBT_FABRICA F WHERE F.CodFabrica = I.CodFabrica) AS Fabrica,
       CASE WHEN C.Markup <> '' THEN REPLACE(printf('%.2f', C.Markup), '.', ',') END AS MarkupCliente,
       CASE WHEN I.Markup <> '' THEN REPLACE(printf('%.2f', I.Markup), '.', ',') END AS MarkupAplicado,
       IFNULL(I.PercDesc1, 0) || ';' || IFNULL((SELECT GROUP_CONCAT(D.PercentualDesconto, ';') FROM TBT_ITEM_CARRINHO_DESC D
                                                 WHERE D.CodCarrinho = I.CodCarrinho AND D.SeqItemPedido = I.CodItemCarrinho), '') AS Descontos
  FROM TBT_ITEM_CARRINHO I
       LEFT JOIN TBT_CARRINHO C ON C.CodCarrinho = I.CodCarrinho
       LEFT JOIN TBT_PRODUTO P ON P.CodProduto = I.CodProduto
       LEFT JOIN TBT_MODELO MOD ON MOD.CodModelo = P.CodModelo AND MOD.CodMarca = P.CodMarca
 WHERE I.CodCarrinho = @Codigo
   AND (I.Excluido IS NULL OR I.Excluido = 0)
   AND I.CodItemCarrinho NOT LIKE '%.%'
   AND (@Referencia IS NULL OR I.CodProduto LIKE '%' || @Referencia || '%' OR P.CodModelo LIKE '%' || @Referencia || '%')
   {Niveis}
 ORDER BY CAST(I.CodItemCarrinho AS INTEGER);
