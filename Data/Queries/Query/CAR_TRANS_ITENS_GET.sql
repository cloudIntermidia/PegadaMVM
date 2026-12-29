SELECT CAST(CodItemCarrinho AS INTEGER) AS CodItemCarrinho, CodProduto, CodGrade, QtdCaixa, QtdTotal, ValorUnitario, ValorUnitarioLiquido,
       CAST(REPLACE(PercDesc, ',', '.') AS REAL) AS PercDesc, CAST(REPLACE(IFNULL(PercDesc1, 0), ',', '.') AS REAL) AS PercDesc1,
       CAST(REPLACE(IFNULL(PercDesc2, 0), ',', '.') AS REAL) AS PercDesc2, CAST(REPLACE(IFNULL(PercDesc3, 0), ',', '.') AS REAL) AS PercDesc3,
       CAST(REPLACE(IFNULL(PercDesc4, 0), ',', '.') AS REAL) AS PercDesc4, CAST(REPLACE(IFNULL(PercDesc5, 0), ',', '.') AS REAL) AS PercDesc5,
       NomeLoja, DataDisponibilidade, Estabelecimento, Localizacao, Markup, ValorUnitarioLiquidoDif, ValorUnitarioLiquidoOriginal,
       CodItemProntaEntrega, CAST(CodInstalacao AS TEXT) AS CodInstalacao
FROM TBT_ITEM_CARRINHO WHERE CodCarrinho = @CodCarrinho ORDER BY CodItemCarrinho;
