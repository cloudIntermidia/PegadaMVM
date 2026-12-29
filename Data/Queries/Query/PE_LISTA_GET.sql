-- PRO_MODELO_PE_GET do PegadaMV (setFiltersPE do PegadaIOS): uma linha por produto, CD e disponibilidade.
-- O estoque e somado inteiro pelo indice IDX_IPE_CATALOGO (por isso o CodProduto > '') e depois desconta as poucas
-- caixas que estao em carrinho, em vez de procurar carrinho para cada caixa.
WITH EM_CARRINHO AS (
	-- Caixa fechada em carrinho aberto ou criticado sai da lista.
	SELECT DISTINCT IC.CodItemProntaEntrega
	FROM TBT_CARRINHO C
	CROSS JOIN TBT_ITEM_CARRINHO IC ON IC.CodCarrinho = C.CodCarrinho
	WHERE C.CodSituacaoPedido IN ('1', '99') AND IC.CodItemProntaEntrega > ''
),
CONSUMO_AVULSO AS (
	-- Estoque avulso e vendido por par: a caixa fica com o saldo.
	SELECT IC.CodItemProntaEntrega, SUM(G.Qtd * IFNULL(NULLIF(IC.QtdCaixa, 0), 1)) AS Pares
	FROM TBT_CARRINHO C
	CROSS JOIN TBT_ITEM_CARRINHO IC ON IC.CodCarrinho = C.CodCarrinho
	CROSS JOIN TBT_GRADE_ITEM_CARRINHO G ON G.CodCarrinho = IC.CodCarrinho AND G.CodItemCarrinho = IC.CodItemCarrinho
	WHERE C.CodTipoPedido = '7' AND C.CodSituacaoPedido IN ('1', '3', '99') AND IC.CodItemProntaEntrega > ''
	GROUP BY IC.CodItemProntaEntrega
),
VEP AS (
	SELECT CodProduto, CodFabrica, DataDisponibilidade, IndEstoqueFuturo, IndEstoqueAvulso,
	       CASE WHEN IndEstoqueFuturo = 0 AND IndEstoqueAvulso = 0 THEN 1 ELSE 0 END AS IndEstoqueDisponivel,
	       SUM(Quantidade) AS Quantidade
	FROM (
		SELECT IPE.CodProduto, IPE.CodFabrica, IPE.DataDisponibilidade,
		       IFNULL(IPE.IndEstoqueFuturo, 0) AS IndEstoqueFuturo, IFNULL(IPE.IndEstoqueAvulso, 0) AS IndEstoqueAvulso,
		       SUM(MAX(0, IPE.Quantidade)) AS Quantidade, COUNT(*) AS Caixas
		FROM TBT_PESSOA_CD PCD
		CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodFabrica = PCD.CodFabrica AND IPE.CodProduto > ''
		WHERE PCD.CodPessoa = @CodPessoaCD
		GROUP BY IPE.CodFabrica, IPE.DataDisponibilidade, IPE.IndEstoqueFuturo, IPE.IndEstoqueAvulso, IPE.CodProduto
		UNION ALL
		SELECT IPE.CodProduto, IPE.CodFabrica, IPE.DataDisponibilidade,
		       IFNULL(IPE.IndEstoqueFuturo, 0), 0, -MAX(0, IPE.Quantidade), -1
		FROM EM_CARRINHO EC
		CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodItemProntaEntrega = EC.CodItemProntaEntrega
		WHERE IFNULL(IPE.IndEstoqueAvulso, 0) = 0
		UNION ALL
		SELECT IPE.CodProduto, IPE.CodFabrica, IPE.DataDisponibilidade,
		       IFNULL(IPE.IndEstoqueFuturo, 0), IPE.IndEstoqueAvulso, -MIN(MAX(0, IPE.Quantidade), CA.Pares), 0
		FROM CONSUMO_AVULSO CA
		CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodItemProntaEntrega = CA.CodItemProntaEntrega
		WHERE IPE.IndEstoqueAvulso > 0
	)
	GROUP BY CodProduto, CodFabrica, DataDisponibilidade, IndEstoqueFuturo, IndEstoqueAvulso
	HAVING SUM(Caixas) > 0 AND (IndEstoqueAvulso = 0 OR SUM(Quantidade) > 0)
)
SELECT N4.Descricao AS Segmento,
       F.Descricao AS DescricaoFabrica,
       L.Descricao AS Linha,
       P.CodModelo,
       CASE WHEN {Promocao} > 0 THEN 1 ELSE 0 END AS ItemEPromocao,
       CASE WHEN P.IndNovidade > 0 THEN 1 ELSE 0 END AS IndNovidade,
       CASE WHEN P.IndMidia > 0 THEN 1 ELSE 0 END AS IndMidia,
       P.CodProduto,
       P.DescricaoCompleta,
       CASE WHEN VEP.IndEstoqueAvulso > 0 THEN 'AVULSO'
            WHEN VEP.DataDisponibilidade IS NULL THEN 'DISPONIVEL'
            ELSE strftime('%d/%m/%Y', VEP.DataDisponibilidade) END AS DataDisponibilidade,
       SUM(VEP.Quantidade) AS Pares,
       VEP.CodFabrica,
       P.CodProdutoFoto,
       M.CodLinha,
       PRECO.Preco AS PrecoVenda,
       MAX(VEP.IndEstoqueAvulso) AS ExibeEstoqueAvulso,
       MAX(VEP.IndEstoqueFuturo) AS IndEstoqueFuturo,
       CASE WHEN {PrecoOriginal} > 0 THEN {PrecoOriginal} ELSE 0 END AS PrecoOriginal,
       (SELECT TP.Moeda FROM TBT_TABELA_PRECO TP WHERE TP.CodTabelaPreco = PRECO.CodTabelaPreco) AS Moeda,
       PRECO.PrecoPVL,
       IFNULL(PRECO.Desconto, 0) AS Desconto,
       CASE WHEN IA.CodProduto IS NULL THEN 0 ELSE 1 END AS Favorito
FROM VEP
CROSS JOIN TBT_PRODUTO P ON P.CodProduto = VEP.CodProduto
LEFT JOIN TBT_MODELO M ON M.CodModelo = P.CodModelo
LEFT JOIN TBT_LINHA L ON L.CodLinha = M.CodLinha
LEFT JOIN TBT_FABRICA F ON F.CodFabrica = VEP.CodFabrica
-- O segmento mudou no servidor: a sincronizacao deixa o antigo, vale o mais recente.
LEFT JOIN TBT_NIVEL_ATRIBUTO N4 ON N4.CodNivel = '4' AND N4.CodAtributo = (
	SELECT NPX.CodAtributo FROM TBT_NIVEL_PRODUTO NPX
	WHERE NPX.CodProduto = P.CodProduto AND NPX.CodNivel = '4'
	ORDER BY NPX.CtrlDataOperacao DESC
	LIMIT 1)
{Precos}
LEFT JOIN TBT_ITEM_ATENDIMENTO IA ON IA.CodAtendimento = @CodAtendimento AND IA.CodProduto = P.CodProduto
WHERE 1 = 1
{Filtros}
GROUP BY N4.Descricao, F.Descricao, F.CodFabrica, L.Descricao, P.CodModelo, P.IndProntaEntrega, P.IndNovidade, P.IndMidia,
         P.CodProduto, P.DescricaoCompleta,
         CASE WHEN VEP.DataDisponibilidade IS NULL THEN 'DISPONIVEL' ELSE strftime('%d/%m/%Y', VEP.DataDisponibilidade) END,
         VEP.IndEstoqueAvulso
ORDER BY {Ordem};
