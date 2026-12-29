-- Numero no icone do Carrinho: as linhas do PRO_CARRINHO_GET do PegadaMV com situacao 1 e 99.
SELECT COUNT(DISTINCT C.CodCarrinho)
FROM TBT_CARRINHO C
INNER JOIN TBT_CLIENTE CLI ON CLI.CodPessoaCliente = C.CodPessoaCliente
LEFT JOIN TBT_ATENDIMENTO A ON A.CodAtendimento = C.CodAtendimento AND A.IndAberto = 1
WHERE (C.CodUsuario = @CodUsuario OR C.CodPessoaRepresentante = @CodPessoa)
  AND C.CodMarca = @CodMarca
  AND C.CodSituacaoPedido IN ('1', '99')
  AND (
	(A.CodAtendimento IS NOT NULL AND C.CodAtendimento = @CodAtendimento)
	OR (
		C.CodSituacaoPedido = '99'
		AND EXISTS (
			SELECT 1
			FROM TBT_ATENDIMENTO ATC
			INNER JOIN TBT_ATENDIMENTO_CLIENTE AC ON AC.CodAtendimento = ATC.CodAtendimento
			WHERE ATC.CodAtendimento = @CodAtendimento
			  AND AC.CodPessoaCliente = C.CodPessoaCliente
			  AND CAST(ATC.CodUsuario AS INTEGER) = CAST(C.CodUsuario AS INTEGER)
		)
	)
  )
  AND NOT (C.CodSituacaoPedido = '99' AND EXISTS (SELECT 1 FROM TBT_PEDIDO PED WHERE PED.CodPedido = C.CodCarrinho));
