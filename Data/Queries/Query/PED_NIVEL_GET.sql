-- Opcoes de um nivel do painel de filtros.
SELECT CodAtributo AS Codigo, Descricao FROM TBT_NIVEL_ATRIBUTO WHERE CodNivel = @CodNivel ORDER BY Descricao;
