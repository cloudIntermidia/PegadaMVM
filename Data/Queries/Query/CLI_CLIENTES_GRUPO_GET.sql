-- clientesForGrupo do PegadaIOS: clientes do grupo na carteira do usuario.
SELECT C.CodPessoaCliente,
       C.RazaoSocial,
       C.NomeFantasia,
       C.CNPJ,
       IFNULL(C.IndAtivo, 0) AS IndAtivo,
       IFNULL(SC.IDExterno, 0) AS IdExternoSituacao,
       IFNULL(C.CreditoLiberado, 0) AS CreditoLiberado,
       IFNULL(C.UsaClasseRisco, 0) AS UsaClasseRisco,
       IFNULL(CR.PermiteDigitacao, 0) AS PermiteDigitacao,
       IFNULL(C.PermiteAjustePreco, 0) AS PermiteAjustePreco,
       IFNULL(C.Markup, 0) AS Markup
FROM TBT_CLIENTE C
INNER JOIN TBT_PESSOA P ON P.CodPessoa = C.CodPessoaCliente
LEFT JOIN TBT_CLASSE_RISCO CR ON CR.CodClasseRisco = C.CodClasseRisco
LEFT JOIN TBT_SITUACAO_CLIENTE SC ON SC.CodSituacaoCliente = C.CodSituacaoCliente
WHERE C.CodGrupoCliente = @CodGrupoCliente
  AND EXISTS (
	SELECT 1
	FROM TBT_MARCA_CLIENTE MC
	WHERE MC.CodPessoaCliente = C.CodPessoaCliente
	  AND ((@CodTipoPessoa = '3' AND MC.CodPessoaVendedor = @CodPessoa) OR MC.CodPessoaRepresentante = @CodPessoa)
  )
  AND NOT (C.CodPessoaCliente LIKE '%.%' AND EXISTS (SELECT 1 FROM TBT_PESSOA PA WHERE PA.CodPessoaAFV = C.CodPessoaCliente))
GROUP BY C.CodPessoaCliente
ORDER BY C.RazaoSocial;
