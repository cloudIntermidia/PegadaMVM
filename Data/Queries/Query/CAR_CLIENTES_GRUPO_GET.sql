-- PRO_CLIENTES_GRUPO_ATENDIMENTO_GET do PegadaMV: clientes do atendimento de grupo e quem recebe o item.
SELECT C.CodPessoaCliente,
       C.RazaoSocial,
       C.CNPJ,
       C.Telefone1,
       EC.Cidade,
       EC.Endereco,
       GC.Descricao AS DescricaoGrupo,
       CASE WHEN C.IndAtivo IS NOT NULL
             AND IFNULL(SC.IDExterno, 0) <> 0
             AND C.CreditoLiberado = 1
             AND (C.UsaClasseRisco = 0 OR (C.UsaClasseRisco = 1 AND IFNULL(CR.PermiteDigitacao, 0) <> 0))
            THEN 1 ELSE 0 END AS PermitePedido,
       IFNULL(AC.IndChecked, 1) AS Marcado
FROM TBT_ATENDIMENTO_CLIENTE AC
INNER JOIN TBT_CLIENTE C ON C.CodPessoaCliente = AC.CodPessoaCliente
INNER JOIN TBT_PESSOA P ON P.CodPessoa = C.CodPessoaCliente
LEFT JOIN TBT_ENDERECO_CLIENTE EC ON EC.CodPessoaCliente = C.CodPessoaCliente AND EC.IndPrincipal = 1
LEFT JOIN TBT_GRUPO_CLIENTE GC ON GC.CodGrupoCliente = C.CodGrupoCliente
LEFT JOIN TBT_CLASSE_RISCO CR ON CR.CodClasseRisco = C.CodClasseRisco
LEFT JOIN TBT_SITUACAO_CLIENTE SC ON SC.CodSituacaoCliente = C.CodSituacaoCliente
WHERE AC.CodAtendimento = @CodAtendimento
  -- Cadastro novo (codigo do aplicativo) que ja voltou do ERP com outro codigo.
  AND NOT EXISTS (SELECT 1 FROM TBT_PESSOA PA WHERE PA.CodPessoaAFV = C.CodPessoaCliente AND C.CodPessoaCliente LIKE '%.%')
GROUP BY C.CodPessoaCliente
ORDER BY C.RazaoSocial;
