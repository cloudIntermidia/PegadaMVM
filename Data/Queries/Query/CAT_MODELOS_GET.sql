-- Porte da PRO_MODELO_GET do PegadaMV (Modelo.m modelosWithFilters do PegadaIOS): uma linha por
-- modelo. Tabela de preco '-1' = nenhuma informada: vale o preco da tabela do cliente e, sem ela,
-- o das tabelas da pessoa logada. O filtro (niveis, tipo de catalogo, +Filtros) vem do CatalogoService.
SELECT
	DADOS.*,
	CASE WHEN DADOS.IndPromocional = 1 AND DADOS.PrecoOriginal > 0 THEN DADOS.PrecoOriginal ELSE NULL END AS PrecoDe,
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
		UPPER(M.Descricao) AS Descricao,

		-- Foto do MODELO; a do produto so entra quando o modelo nao tem codigo de foto.
		CASE WHEN IFNULL(M.CodProdutoFoto, '') = '' THEN P.CodProdutoFoto ELSE M.CodProdutoFoto END AS CodProdutoFoto,

		PRECO.CodTabelaPreco AS CodTabelaPreco,
		CASE WHEN F.Sigla IS NULL THEN '' ELSE F.Sigla END AS Sigla,
		MAX(VEP.IndEstoqueDisponivel) AS ExibeProntaEntrega,
		CASE WHEN IFNULL(PRECO.Desconto, 0) > 0 THEN 1 ELSE 0 END AS ExibeSetaBaixoVermelha,
		P.IndNovidade AS ExibeNew,
		MAX(P.IndMidia) AS ExibeTV,
		MAX(VEPFU.IndEstoqueFuturo) AS ExibeCaixaAzul,
		CASE
			WHEN @CodTabelaPreco = '-1' THEN P.VendaBloqueada
			ELSE CASE WHEN PRECO.HabilitaVenda = 0 THEN 1 ELSE 0 END
		END AS ExibeForaLinha,
		VEP.QUANTIDADE AS Estoque,
		VEPFU.QUANTIDADE AS EstoqueFuturo,
		VEPA.QUANTIDADE AS EstoqueAvulso,
		MAX(VEPA.IndEstoqueAvulso) AS ExibeEstoqueAvulso,

		-- Tem de ser o ULTIMO MAX do SELECT: no SQLite as colunas soltas (P.CodProduto = produto que
		-- abre primeiro nas Combinacoes) vem da linha escolhida por ele.
		MAX(P.IndCampeaoVenda) AS ExibeTrofeu,

		CASE
			WHEN @CodTabelaPreco = '-1' THEN CASE WHEN Promo.Preco > 0 THEN 1 ELSE 0 END
			ELSE CASE WHEN IFNULL(PRECO.IndPromocional, 0) > 0 THEN 1 ELSE 0 END
		END AS IndPromocional,
		CASE
			WHEN @CodTabelaPreco = '-1' THEN CASE WHEN Promo.PrecoOriginal > 0 THEN Promo.PrecoOriginal ELSE 0 END
			ELSE CASE WHEN PRECO.PrecoOriginal > 0 THEN PRECO.PrecoOriginal ELSE 0 END
		END AS PrecoOriginal,
		CASE WHEN @CodTabelaPreco = '-1' THEN IFNULL(PRECO_CLIENTE.PrecoPVL, PRECO.PrecoPVL) ELSE PRECO.PrecoPVL END AS PrecoPVL,
		CASE WHEN @CodTabelaPreco = '-1' THEN IFNULL(PRECO_CLIENTE.Preco, PRECO.Preco) ELSE PRECO.Preco END AS Preco,
		CASE WHEN @CodTabelaPreco = '-1' THEN IFNULL(PRECO_CLIENTE.Moeda, PRECO.Moeda) ELSE PRECO.Moeda END AS Moeda,
		IFNULL(PRECO.Desconto, 0) AS Desconto,
		IFNULL(M.Ranking, 9999999) AS Ranking,
		CASE WHEN SoPE.CodModelo IS NOT NULL THEN 1 ELSE 0 END AS IsSoPE

	FROM TBT_PRODUTO P

	INNER JOIN TBT_MODELO M ON P.CodModelo = M.CodModelo

	-- Exige que o produto tenha algum nivel, sem repetir a linha por nivel. NP e usado pelo filtro de niveis.
	INNER JOIN TBT_PRODUTO NP ON NP.CodProduto = P.CodProduto
		AND EXISTS (SELECT 1 FROM TBT_NIVEL_PRODUTO NPX WHERE NPX.CodProduto = P.CodProduto)

	LEFT JOIN TBT_LINHA L ON L.CodLinha = M.CodLinha
	LEFT JOIN TBT_FABRICA F ON F.CodFabrica = L.CodFabrica

	-- Preco nas tabelas do cliente: so interessa sem tabela informada
	LEFT JOIN
	(
		SELECT ITP.Preco, TP.CodTabelaPreco, ITP.CodProduto, TP.Moeda, ITP.PrecoPVL
		FROM TBT_ITEM_TABELA_PRECO ITP
		INNER JOIN TBT_TABELA_PRECO TP ON TP.CodTabelaPreco = ITP.CodTabelaPreco
		INNER JOIN TBT_PESSOA_TABELA_PRECO PTP ON PTP.CodTabelaPreco = TP.CodTabelaPreco AND PTP.CodPessoa = @CodPessoaCliente
		WHERE @CodTabelaPreco = '-1'
		  AND TP.IndAtivo = 1
		  AND TP.InicioVigencia <= DATE('NOW')
		  AND TP.FinalVigencia >= DATE('NOW')
		GROUP BY CodProduto
	) PRECO_CLIENTE ON PRECO_CLIENTE.CodProduto = P.CodProduto

	-- Preco na tabela informada ou, sem ela, nas tabelas da pessoa
	LEFT JOIN
	(
		SELECT ITP.Preco, TP.CodTabelaPreco, ITP.CodProduto, TP.Moeda, ITP.PrecoPVL, ITP.PrecoOriginal,
		       ITP.IndPromocional, ITP.Desconto, ITP.HabilitaVenda
		FROM TBT_ITEM_TABELA_PRECO ITP
		INNER JOIN TBT_TABELA_PRECO TP ON TP.CodTabelaPreco = ITP.CodTabelaPreco
		WHERE TP.IndAtivo = 1
		  AND TP.InicioVigencia <= DATE('NOW')
		  AND TP.FinalVigencia >= DATE('NOW')
		  AND TP.CodTabelaPreco IN (
			SELECT @CodTabelaPreco WHERE @CodTabelaPreco <> '-1'
			UNION ALL
			SELECT PTPF.CodTabelaPreco FROM TBT_PESSOA_TABELA_PRECO PTPF
			WHERE @CodTabelaPreco = '-1' AND PTPF.CodPessoa = @CodPessoa
		  )
		GROUP BY CodProduto
	) PRECO ON PRECO.CodProduto = P.CodProduto

	-- Os tres blocos de estoque somam por produto antes de cruzar com TBT_PRODUTO. O CodProduto > '' nao
	-- filtra nada: e o que permite usar o indice parcial IDX_IPE_CATALOGO (ver atualizacoes.sql).

	-- Pronta entrega disponivel
	LEFT JOIN
	(
		SELECT P2.CodModelo, SUM(E.QUANTIDADE) AS QUANTIDADE, 1 AS IndEstoqueDisponivel
		FROM
		(
			SELECT IPE.CodProduto, SUM(IPE.Quantidade) AS QUANTIDADE
			FROM TBT_PESSOA_CD PCD
			CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodFabrica = PCD.CodFabrica
			WHERE PCD.CodPessoa = @CodigoPessoaCD
			  AND IPE.DataDisponibilidade IS NULL
			  AND IFNULL(IPE.IndEstoqueFuturo, 0) = 0
			  AND IFNULL(IPE.IndEstoqueAvulso, 0) = 0
			  AND IPE.CodProduto > ''
			GROUP BY IPE.CodProduto
		) E
		CROSS JOIN TBT_PRODUTO P2 ON P2.CodProduto = E.CodProduto AND P2.IndProntaEntrega = 1
		WHERE IFNULL(P2.VendaBloqueada, 0) = 0
		GROUP BY P2.CodModelo
		HAVING SUM(E.QUANTIDADE) > 0
	) VEP ON VEP.CodModelo = P.CodModelo

	-- Favoritos do atendimento
	LEFT JOIN TBT_ITEM_ATENDIMENTO IA ON IA.CodAtendimento = @CodAtendimento AND IA.CodProduto = P.CodProduto

	-- Promocao: so interessa sem tabela informada ou no filtro de promocao sem cliente
	LEFT JOIN
	(
		SELECT CodProduto, MAX(ITP.Preco) AS Preco, PrecoOriginal
		FROM TBT_TABELA_PRECO T
		INNER JOIN TBT_ITEM_TABELA_PRECO ITP ON T.CodTabelaPreco = ITP.CodTabelaPreco AND ITP.IndPromocional = 1
		INNER JOIN TBT_PESSOA_TABELA_PRECO PTP ON T.CodTabelaPreco = PTP.CodTabelaPreco AND PTP.CodPessoa = @CodPessoa
		WHERE (@CodTabelaPreco = '-1' OR @CodPessoaCliente = '-1')
		  AND T.InicioVigencia <= DATE('NOW')
		  AND T.FinalVigencia >= DATE('NOW')
		GROUP BY CodProduto
	) Promo ON P.CodProduto = Promo.CodProduto

	-- Estoque futuro (caixa azul)
	LEFT JOIN
	(
		SELECT P2.CodModelo, SUM(E.QUANTIDADE) AS QUANTIDADE, MAX(E.IndEstoqueFuturo) AS IndEstoqueFuturo
		FROM
		(
			SELECT IPE.CodProduto, SUM(IPE.Quantidade) AS QUANTIDADE, MAX(IPE.IndEstoqueFuturo) AS IndEstoqueFuturo
			FROM TBT_PESSOA_CD PCD
			CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodFabrica = PCD.CodFabrica
			WHERE ('-1' = @CodPessoa OR PCD.CodPessoa = @CodPessoa)
			  AND IPE.DataDisponibilidade IS NOT NULL
			  AND IPE.CodProduto > ''
			GROUP BY IPE.CodProduto
		) E
		CROSS JOIN TBT_PRODUTO P2 ON P2.CodProduto = E.CodProduto AND P2.IndProntaEntrega = 1
		GROUP BY P2.CodModelo
		HAVING SUM(E.QUANTIDADE) > 0
	) VEPFU ON VEPFU.CodModelo = P.CodModelo

	-- Estoque avulso
	LEFT JOIN
	(
		SELECT P2.CodModelo, SUM(E.QUANTIDADE) AS QUANTIDADE, MAX(E.IndEstoqueAvulso) AS IndEstoqueAvulso
		FROM
		(
			SELECT IPE.CodProduto, SUM(IPE.Quantidade) AS QUANTIDADE, MAX(IPE.IndEstoqueAvulso) AS IndEstoqueAvulso
			FROM TBT_PESSOA_CD PCD
			CROSS JOIN TBT_ITEM_PRONTA_ENTREGA IPE ON IPE.CodFabrica = PCD.CodFabrica
			WHERE PCD.CodPessoa = @CodigoPessoaCD
			  AND IPE.IndEstoqueAvulso > 0
			  AND IPE.CodProduto > ''
			GROUP BY IPE.CodProduto
		) E
		CROSS JOIN TBT_PRODUTO P2 ON P2.CodProduto = E.CodProduto AND P2.IndProntaEntrega = 1
		GROUP BY P2.CodModelo
		HAVING SUM(E.QUANTIDADE) > 0
	) VEPA ON VEPA.CodModelo = P.CodModelo

	-- Somente pronta entrega: venda liberada so pelo estoque, com o prazo do preco ja vencido.
	-- Parte das mesmas tabelas de preco do bloco PRECO, unico com quem ele cruza.
	LEFT JOIN
	(
		SELECT P1.CodModelo, ITP.CodTabelaPreco
		FROM TBT_ITEM_TABELA_PRECO ITP
		CROSS JOIN TBT_PRODUTO P1 ON P1.CodProduto = ITP.CodProduto
		WHERE ITP.CodTabelaPreco IN (
			SELECT @CodTabelaPreco WHERE @CodTabelaPreco <> '-1'
			UNION ALL
			SELECT PTPF.CodTabelaPreco FROM TBT_PESSOA_TABELA_PRECO PTPF
			WHERE @CodTabelaPreco = '-1' AND PTPF.CodPessoa = @CodPessoa
		  )
		  AND ITP.HabilitaVendaPE = '1'
		  AND ITP.HabilitaVenda = '1'
		  AND ITP.DataPrecoFim < DATE('NOW')
		GROUP BY P1.CodModelo, ITP.CodTabelaPreco
	) SoPE ON SoPE.CodModelo = P.CodModelo AND SoPE.CodTabelaPreco = PRECO.CodTabelaPreco

	WHERE 1 = 1
	{Filtros}
	GROUP BY M.CodMarca, M.CodLinha, M.CodModelo, M.Descricao, M.Ranking, M.CodProdutoFoto

) DADOS
ORDER BY
	CASE WHEN UPPER(DADOS.Descricao) = 'MASCULINO' THEN 1 ELSE 2 END,
	DADOS.Ranking, DADOS.CodModelo, DADOS.ExibeForaLinha;
