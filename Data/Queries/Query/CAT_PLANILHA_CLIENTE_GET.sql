-- Cliente do atendimento na planilha do catalogo (PRO_CLIENTE_CODE_GET, PRO_PREPOSTOS_GET, PRO_REPRESENTANTE_POR_PREP_GET
-- e PRO_PESSOA_GET do PegadaMV). Com preposto logado os nomes levam o codigo na frente.
SELECT C.CNPJ AS Cnpj,
       C.RazaoSocial AS RazaoSocial,
       C.NomeFantasia AS NomeFantasia,
       C.Telefone1 AS Telefone,
       (SELECT CASE WHEN @CodTipoPessoa = '3' THEN P.CodPessoa || ' - ' || P.Nome ELSE P.Nome END
          FROM TBT_PESSOA P
         INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaRepresentante = P.CodPessoa
         WHERE MC.CodPessoaVendedor = @CodPessoa
         ORDER BY CASE WHEN @CodTipoPessoa = '3' THEN P.Nome END
         LIMIT 1) AS Representante,
       (SELECT P.CodPessoa || ' - ' || P.Nome
          FROM TBT_PESSOA P
         INNER JOIN TBT_MARCA_CLIENTE MC ON MC.CodPessoaVendedor = P.CodPessoa
         WHERE @CodTipoPessoa = '3' AND P.CodPessoa = @CodPessoa
         LIMIT 1) AS Preposto
  FROM TBT_CLIENTE C
 WHERE C.CodPessoaCliente = @CodPessoaCliente
 LIMIT 1;
