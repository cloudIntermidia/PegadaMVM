SELECT U.CodUsuario, U.CodPessoa, U.Login, U.Senha, U.SenhaCripto, U.IndAtivo,
       P.CodTabelaPreco, U.CodMarca, U.TipoMercado,
       IFNULL(U.IndControleComissao, 0) = 1 AS IndControleComissao
  FROM TBT_USUARIO U
 INNER JOIN TBT_PESSOA P ON U.CodPessoa = P.CodPessoa
 WHERE U.IndAtivo = 1
   AND P.IndAtivo = 1
   AND UPPER(U.Login) = UPPER(@Login);
