-- Roda em toda abertura do banco (ver DatabaseInitializer): so comandos que podem repetir.

-- Traducao das opcoes (NIVEL_IDIOMA) e dos titulos (CONFIG_NIVEL_IDIOMA) dos filtros do Catalogo.
CREATE TABLE IF NOT EXISTS TBT_NIVEL_IDIOMA(
    CodNivel            varchar(20)       NOT NULL,
    CodIdioma           varchar(10)       NOT NULL,
    Nivel               varchar(20)       NOT NULL,
    Descricao           varchar(200)      NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_TBT_NIVEL_IDIOMA PRIMARY KEY (CodNivel, CodIdioma, Nivel)
);


CREATE TABLE IF NOT EXISTS SYNC_NIVEL_IDIOMA(
    CodNivel            varchar(20)       NOT NULL,
    CodIdioma           varchar(10)       NOT NULL,
    Nivel               varchar(20)       NOT NULL,
    Descricao           varchar(200)      NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_SYNC_NIVEL_IDIOMA PRIMARY KEY (CodNivel, CodIdioma, Nivel)
);

CREATE TABLE IF NOT EXISTS TBT_CONFIG_NIVEL_IDIOMA(
    CodNivel            varchar(20)       NOT NULL,
    CodIdioma           varchar(8)        NOT NULL,
    CodMarca            varchar(8)        NOT NULL,
    Titulo              varchar(50)       NOT NULL,
    Observacao          varchar(200)      NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NOT NULL,
    CONSTRAINT PK_TBT_CONFIG_NIVEL_IDIOMA PRIMARY KEY (CodNivel, CodIdioma, CodMarca)
);

CREATE TABLE IF NOT EXISTS SYNC_CONFIG_NIVEL_IDIOMA(
    CodNivel            varchar(20)       NOT NULL,
    CodIdioma           varchar(8)        NOT NULL,
    CodMarca            varchar(8)        NOT NULL,
    Titulo              varchar(50)       NOT NULL,
    Observacao          varchar(200)      NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NOT NULL,
    CONSTRAINT PK_SYNC_CONFIG_NIVEL_IDIOMA PRIMARY KEY (CodNivel, CodIdioma, CodMarca)
);

-- Atende sozinho os blocos de estoque da busca do Catalogo (CAT_MODELOS_GET). Parcial de proposito: so e
-- usado por consulta que repete o CodProduto > '', para nao mudar o plano (e a ordem) das demais.
CREATE INDEX IF NOT EXISTS IDX_IPE_CATALOGO ON TBT_ITEM_PRONTA_ENTREGA(CodFabrica, DataDisponibilidade, IndEstoqueFuturo, IndEstoqueAvulso, CodProduto, Quantidade) WHERE CodProduto > '';

-- Cadastro de cliente: combos de Pais e de Cargo do contato.
CREATE TABLE IF NOT EXISTS TBT_PAIS(
    CodPais             text              NULL,
    Descricao           text              NULL,
    CtrlDataOperacao    text              NULL,
    ID                  real              NOT NULL PRIMARY KEY
);

CREATE TABLE IF NOT EXISTS SYNC_PAIS(
    CodPais             text              NULL,
    Descricao           text              NULL,
    CtrlDataOperacao    text              NULL,
    ID                  real              NOT NULL PRIMARY KEY
);

CREATE TABLE IF NOT EXISTS TBT_CARGO(
    Descricao           text              NULL,
    CtrlDataOperacao    text              NULL,
    ID                  real              NOT NULL PRIMARY KEY
);

CREATE TABLE IF NOT EXISTS SYNC_CARGO(
    Descricao           text              NULL,
    CtrlDataOperacao    text              NULL,
    ID                  real              NOT NULL PRIMARY KEY
);

-- Tamanho da grade no pais do cliente (Carrinho, Pronta Entrega e PDF). As consultas precisam da tabela
-- mesmo antes da primeira sincronizacao.
CREATE TABLE IF NOT EXISTS TBT_DERIVACAO_PAIS(
    CodPais             varchar(20)       NOT NULL,
    CodDerivacao        varchar(10)       NOT NULL,
    DescricaoDerivacao  varchar(20)       NULL,
    IndAtivo            int               NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_TBT_DERIVACAO_PAIS PRIMARY KEY (CodPais, CodDerivacao)
);

CREATE TABLE IF NOT EXISTS SYNC_DERIVACAO_PAIS(
    CodPais             varchar(20)       NOT NULL,
    CodDerivacao        varchar(10)       NOT NULL,
    DescricaoDerivacao  varchar(20)       NULL,
    IndAtivo            int               NULL,
    CtrlDataOperacao    datetime          NULL,
    ID                  numeric(12, 0)    NULL,
    CONSTRAINT PK_SYNC_DERIVACAO_PAIS PRIMARY KEY (CodPais, CodDerivacao)
);
