-- Uma tabela de preco pelo codigo (PRO_TABELA_PRECO_CODE_GET / BuscarTabelaPrecoPorCode do
-- PegadaMV) - usada pra resolver o NOME (Descricao) da tabela ja vinculada ao atendimento
-- atual, pra mostrar no botao "Tabela Preco" do Catalogo.
SELECT
    CodTabelaPreco,
    Descricao
FROM TBT_TABELA_PRECO
WHERE CodTabelaPreco = @CodTabelaPreco;
