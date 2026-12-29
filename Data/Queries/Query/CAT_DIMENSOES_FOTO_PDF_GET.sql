-- Largura e altura fixas da foto no PDF do catalogo; vazio = na proporcao da foto.
SELECT (SELECT Valor FROM TBT_PARAMETRO WHERE CodParametro = 'DIMENSOESIMGPDFW') AS Codigo,
       (SELECT Valor FROM TBT_PARAMETRO WHERE CodParametro = 'DIMENSOESIMGPDFH') AS Descricao;
