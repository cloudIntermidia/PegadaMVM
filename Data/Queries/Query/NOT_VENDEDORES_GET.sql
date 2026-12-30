-- NOTAFISCAL_COMBO_VENDEDORES_IOS do PegadaMV: o proprio usuario e mais, para o gerente, todos os usuarios ativos;
-- para o representante, os usuarios ativos que sao vendedores dos clientes dele.
SELECT P.CodPessoa AS Codigo, P.Nome AS Descricao
  FROM TBT_PESSOA P
 WHERE P.Nome IS NOT NULL
   AND (P.CodPessoa = @CodPessoa
        OR P.CodPessoa IN (SELECT U.CodPessoa FROM TBT_USUARIO U
                            WHERE U.IndAtivo = 1
                              AND (@CodTipoPessoa = '1'
                                   OR (@CodTipoPessoa = '2' AND U.CodPessoa IN (SELECT MC.CodPessoaVendedor FROM TBT_MARCA_CLIENTE MC
                                                                                 WHERE MC.CodPessoaRepresentante = @CodPessoa)))))
 GROUP BY P.CodPessoa
 ORDER BY CASE WHEN @CodTipoPessoa = '1' THEN P.Nome ELSE P.CodPessoa END;
