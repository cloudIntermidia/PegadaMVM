-- COMBO_VENDEDORES_PEDIDO do PegadaMV: vendedores com pedido de cliente do representante, na ordem do numero.
SELECT PES.CodPessoa AS Codigo, PES.CodPessoa || ' - ' || PES.Nome AS Descricao
  FROM TBT_PESSOA PES
 WHERE PES.CodTipoPessoa = '3'
   AND PES.CodPessoa IN (
           SELECT P.CodPessoaPreposto FROM TBT_PEDIDO P
            WHERE P.CodPessoaCliente IN (
                      SELECT MC.CodPessoaCliente FROM TBT_MARCA_CLIENTE MC
                       WHERE MC.CodMarca = '1'
                         AND MC.CodPessoaRepresentante = CASE WHEN @CodTipoPessoa = '2' THEN @CodPessoa
                             ELSE (SELECT P2.CodPessoa FROM TBT_PESSOA P2
                                    WHERE P2.CodPessoa IN (SELECT MC2.CodPessoaRepresentante FROM TBT_MARCA_CLIENTE MC2 WHERE MC2.CodPessoaVendedor = @CodPessoa)
                                    LIMIT 1) END)
       )
 GROUP BY PES.CodPessoa
 ORDER BY CAST(SUBSTR(PES.CodPessoa, 2) AS INTEGER), PES.CodPessoa;
