-- Porte da PRO_MODELO_PRODUTOS_GET do PegadaMV (ProdutoCatalogo.m produtosWithModelo do PegadaIOS): uma
-- linha por cor, de um modelo (Combinacoes) ou de todos os da consulta (impressao). Tabela de preco '-1' = nenhuma informada: valem as tabelas da pessoa logada.
-- O filtro (niveis, tipo de catalogo, +Filtros, "possui preco") e as colunas extras da planilha vem do CatalogoService.
WITH CORES AS (SELECT CodProduto, IndProntaEntrega FROM TBT_PRODUTO {FiltroCores}),
TABELAS AS
(
	SELECT TP.CodTabelaPreco, TP.Moeda
	FROM TBT_TABELA_PRECO TP
	WHERE TP.IndAtivo = 1
	  AND TP.InicioVigencia <= DATE('NOW')
	  AND TP.FinalVigencia >= DATE('NOW')
	  AND TP.CodTabelaPreco IN (
		SELECT @CodTabelaPreco WHERE @CodTabelaPreco <> '-1'
		UNION ALL
		SELECT PTPF.CodTabelaPreco FROM TBT_PESSOA_TABELA_PRECO PTPF
		WHERE @CodTabelaPreco = '-1' AND PTPF.CodPessoa = @CodPessoa
	  )
)
SELECT
	DADOS.*,
	DADOS.IndPromocional AS ExibeEtiquetaPromocao,
	CASE WHEN DADOS.IndPromocional = 1 AND DADOS.PrecoOriginal > 0 THEN DADOS.PrecoOriginal ELSE NULL END AS PrecoDe,
	CASE WHEN DADOS.Desconto > 0 THEN 1 ELSE 0 END AS ExibeSetaBaixoVermelha,
	CASE
		WHEN DADOS.Desconto > 0 AND DADOS.Preco > 0
			THEN ROUND(DADOS.Preco - ((DADOS.Desconto * DADOS.Preco) / 100.0), 2)
		WHEN DADOS.Desconto > 0 AND IFNULL(DADOS.Preco, 0) <= 0 AND DADOS.PrecoOriginal > 0
			THEN ROUND(DADOS.PrecoOriginal - ((DADOS.Desconto * DADOS.PrecoOriginal) / 100.0), 2)
		ELSE ROUND(DADOS.Preco, 2)
	END AS PrecoPor
FROM
(
	SELECT
		M.CodModelo AS CodModelo,
		P.CodProduto AS CodProduto,
		P.CodProduto AS Descricao,
		P.DescricaoCompleta AS DescricaoCompleta,
		P.CodProduto || ' - ' || UPPER(P.Descricao) AS DescricaoProdutoModelo,
		P.CodProdutoFoto AS CodProdutoFoto,
		CASE WHEN F.Sigla IS NULL THEN '' ELSE F.Sigla END AS Sigla,
		F.Descricao AS DescricaoFabrica,
		L.Descricao AS DescricaoLinha,
		M.CodLinha AS CodLinha,
		M.TamanhosPossiveis AS TamanhoCorrugado,
		P.IndCampeaoVenda AS ExibeTrofeu,
		P.IndMidia AS ExibeTV,
		P.IndNovidade AS ExibeNew,
		VEP.IndEstoqueDisponivel AS ExibeProntaEntrega,
		VEP.QUANTIDADE AS Estoque,
		VEPFU.IndEstoqueFuturo AS ExibeCaixaAzul,
		VEPFU.QUANTIDADE AS EstoqueFuturo,
		VEPA.IndEstoqueAvulso AS ExibeEstoqueAvulso,
		VEPA.QUANTIDADE AS EstoqueAvulso,
		CASE WHEN IA.CodProduto IS NULL THEN 0 ELSE 1 END AS ItemChecado,

		-- Com tabela, fora de linha e o HabilitaVenda do item nela.
		CASE
			WHEN @CodTabelaPreco = '-1' THEN P.VendaBloqueada
			ELSE CASE WHEN PRECO.HabilitaVenda = 0 THEN 1 ELSE 0 END
		END AS ExibeForaLinha,
		CASE
			WHEN @CodTabelaPreco = '-1' THEN CASE WHEN Promo.Preco > 0 THEN 1 ELSE 0 END
			ELSE CASE WHEN IFNULL(PRECO.IndPromocional, 0) > 0 THEN 1 ELSE 0 END
		END AS IndPromocional,
		CASE
			WHEN @CodTabelaPreco = '-1' THEN CASE WHEN Promo.PrecoOriginal > 0 THEN Promo.PrecoOriginal ELSE 0 END
			ELSE CASE WHEN PRECO.PrecoOriginal > 0 THEN PRECO.PrecoOriginal ELSE 0 END
		END AS PrecoOriginal,
		PRECO.CodTabelaPreco AS CodTabelaPreco,
		PRECO.Moeda AS Moeda,
		PRECO.PrecoPVL AS PrecoPVL,
		PRECO.Preco AS Preco,
		IFNULL(PRECO.Desconto, 0) AS Desconto,
		P.Ranking AS Ranking,
		IFNULL(M.Ranking, 9999999) AS RankingModelo,
		CASE WHEN SoPE.CodProduto IS NOT NULL THEN 1 ELSE 0 END AS IsSoPE
		{Extras}

	FROM TBT_PRODUTO P

	INNER JOIN TBT_MODELO M ON P.CodModelo = M.CodModelo

	-- Exige que o produto tenha algum nivel, sem repetir a linha por nivel. NP e usado pelo filtro de niveis.
	INNER JOIN TBT_PRODUTO NP ON NP.CodProduto = P.CodProduto
		AND EXISTS (SELECT 1 FROM TBT_NIVEL_PRODUTO NPX WHERE NPX.CodProduto = P.CodProduto)

	LEFT JOIN TBT_LINHA L ON L.CodLinha = M.CodLinha
	LEFT JOIN TBT_FABRICA F ON F.CodFabrica = L.CodFabrica

	LEFT JOIN
	(
		SELECT ITP.CodProduto, ITP.CodTabelaPreco, T.Moeda, ITP.Preco, ITP.PrecoOriginal, ITP.IndPromocional, ITP.Desconto,
		       ITP.HabilitaVenda, ITP.PrecoPVL
		FROM CORES C
		CROSS JOIN TBT_ITEM_TABELA_PRECO ITP ON ITP.CodProduto = C.CodProduto
		INNER JOIN TABELAS T ON T.CodTabelaPreco = ITP.CodTabelaPreco
		GROUP BY ITP.CodProduto
	) PRECO ON PRECO.CodProduto = P.CodProduto

	-- Pronta entrega disponivel (caixa), nos CDs da pessoa
	LEFT JOIN
	(
		SELECT IPE.CodProduto, SUM(IPE.Quantidade) AS QUANTIDADE, 1 AS IndEstoqueDisponivel,
		       COUNT(DISTINCT IPE.CodItemProntaEntrega) AS QtdCaixa
		FROM CORES C
		CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodProduto = C.CodProduto
		INNER JOIN TBT_PESSOA_CD PCD ON PCD.CodFabrica = IPE.CodFabrica AND PCD.CodPessoa = @CodigoPessoaCD
		WHERE C.IndProntaEntrega = 1
		  AND IPE.DataDisponibilidade IS NULL
		  AND IFNULL(IPE.IndEstoqueFuturo, 0) = 0
		  AND IFNULL(IPE.IndEstoqueAvulso, 0) = 0
		GROUP BY IPE.CodProduto
		HAVING SUM(IPE.Quantidade) > 0
	) VEP ON VEP.CodProduto = P.CodProduto

	-- Favoritos do atendimento
	LEFT JOIN TBT_ITEM_ATENDIMENTO IA ON IA.CodAtendimento = @CodAtendimento AND IA.CodProduto = P.CodProduto

	-- Promocao: vale sem tabela informada ou no filtro de promocao sem cliente
	LEFT JOIN
	(
		SELECT ITP.CodProduto, MAX(ITP.Preco) AS Preco, ITP.PrecoOriginal
		FROM CORES C
		CROSS JOIN TBT_ITEM_TABELA_PRECO ITP ON ITP.CodProduto = C.CodProduto AND ITP.IndPromocional = 1
		INNER JOIN TBT_TABELA_PRECO T ON T.CodTabelaPreco = ITP.CodTabelaPreco
		INNER JOIN TBT_PESSOA_TABELA_PRECO PTP ON PTP.CodTabelaPreco = T.CodTabelaPreco AND PTP.CodPessoa = @CodPessoa
		WHERE T.InicioVigencia <= DATE('NOW')
		  AND T.FinalVigencia >= DATE('NOW')
		GROUP BY ITP.CodProduto
	) Promo ON Promo.CodProduto = P.CodProduto

	-- Estoque futuro (caixa azul)
	LEFT JOIN
	(
		SELECT IPE.CodProduto, SUM(IPE.Quantidade) AS QUANTIDADE, MAX(IPE.IndEstoqueFuturo) AS IndEstoqueFuturo
		FROM CORES C
		CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodProduto = C.CodProduto
		INNER JOIN TBT_PESSOA_CD PCD ON PCD.CodFabrica = IPE.CodFabrica AND ('-1' = @CodPessoa OR PCD.CodPessoa = @CodPessoa)
		WHERE C.IndProntaEntrega = 1
		  AND IPE.DataDisponibilidade IS NOT NULL
		GROUP BY IPE.CodProduto
		HAVING SUM(IPE.Quantidade) > 0
	) VEPFU ON VEPFU.CodProduto = P.CodProduto

	-- Estoque avulso
	LEFT JOIN
	(
		SELECT IPE.CodProduto, SUM(IPE.Quantidade) AS QUANTIDADE, MAX(IPE.IndEstoqueAvulso) AS IndEstoqueAvulso
		FROM CORES C
		CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodProduto = C.CodProduto
		INNER JOIN TBT_PESSOA_CD PCD ON PCD.CodFabrica = IPE.CodFabrica AND PCD.CodPessoa = @CodigoPessoaCD
		WHERE C.IndProntaEntrega = 1
		  AND IFNULL(IPE.IndEstoqueAvulso, 0) > 0
		GROUP BY IPE.CodProduto
		HAVING SUM(IPE.Quantidade) > 0
	) VEPA ON VEPA.CodProduto = P.CodProduto

	-- Somente pronta entrega (caminhao azul): aqui e por cor, nao pelo modelo.
	LEFT JOIN
	(
		SELECT DISTINCT ITP.CodProduto, ITP.CodTabelaPreco
		FROM CORES C
		CROSS JOIN TBT_ITEM_TABELA_PRECO ITP ON ITP.CodProduto = C.CodProduto
		WHERE ITP.HabilitaVendaPE = '1'
		  AND ITP.HabilitaVenda = '1'
		  AND ITP.DataPrecoFim < DATE('NOW')
	) SoPE ON SoPE.CodProduto = P.CodProduto AND SoPE.CodTabelaPreco = PRECO.CodTabelaPreco

	WHERE {Escopo}
	{Filtros}
	GROUP BY P.CodProduto

) DADOS
ORDER BY CASE WHEN DADOS.CodProduto = @CodProdutoAtual THEN 0 ELSE 1 END,
         DADOS.RankingModelo, DADOS.CodModelo, DADOS.Ranking, DADOS.CodProduto;
