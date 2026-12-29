-- Cabecalho do carrinho de onde os itens saem (desmembrar e copiar).
SELECT CodCarrinho, CodAtendimento, CodPessoaCliente, CodTabelaPreco, CodAgrupamentoLinha, CodTipoPedido, CodFabrica, CodSemana, DataEntrega
FROM TBT_CARRINHO WHERE CodCarrinho = @CodCarrinho;
