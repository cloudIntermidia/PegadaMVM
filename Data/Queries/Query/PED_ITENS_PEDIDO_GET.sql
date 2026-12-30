-- PRO_ITEM_PEDIDO_TELA do PegadaMV, parte dos pedidos do ERP. Produto fora do cadastro: o modelo e o primeiro trecho do codigo.
SELECT I.CodItemPedido,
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
       I.NumeroNF AS NotaFiscal,
       (SELECT NF.DataEmissao FROM TBT_NOTA_FISCAL NF
         WHERE NF.CodEmpresa = I.CodEmpresa AND NF.NumeroNF = I.NumeroNF AND NF.SerieNF = I.SerieNF LIMIT 1) AS DataEmissaoNF,
       (SELECT SP.Descricao FROM TBT_SITUACAO_PEDIDO SP
         WHERE SP.CodSituacaoPedido = IFNULL(I.CodSituacaoPedido, (SELECT PE.CodSituacaoPedido FROM TBT_PEDIDO PE WHERE PE.CodPedido = I.CodPedido))) AS SituacaoItem,
       (SELECT F.Descricao FROM TBT_FABRICA F WHERE F.CodFabrica = I.CodFabrica) AS Fabrica,
       I.PercComissaoItem,
       I.DistribuicaoGrade,
       CASE WHEN I.Markup <> '' THEN REPLACE(printf('%.2f', I.Markup), '.', ',') END AS MarkupCliente,
       CASE WHEN I.MarkupAplicado <> '' THEN REPLACE(printf('%.2f', I.MarkupAplicado), '.', ',') END AS MarkupAplicado,
       IFNULL(I.PerDs1, 0) || ';' || IFNULL(I.PerDs2, 0) || ';' || IFNULL(I.PerDs3, 0) || ';' || IFNULL(I.PerDs4, 0) AS Descontos
  FROM TBT_ITEM_PEDIDO I
       LEFT JOIN TBT_PRODUTO P ON P.CodProduto = I.CodProduto
       LEFT JOIN TBT_MODELO MOD ON MOD.CodModelo = P.CodModelo AND MOD.CodMarca = P.CodMarca
 WHERE I.CodPedido = @Codigo
   AND (I.Excluido IS NULL OR I.Excluido = 0)
   AND I.CodItemPedido NOT LIKE '%.%'
   AND (@Referencia IS NULL OR I.CodProduto LIKE '%' || @Referencia || '%' OR P.CodModelo LIKE '%' || @Referencia || '%')
   {Niveis}
 ORDER BY CAST(I.CodItemPedido AS INTEGER);
