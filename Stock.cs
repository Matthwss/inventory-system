using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Almox
{
    public sealed class Item
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Code, Category;
        public int Quantity, Minimum;
        public bool Archived;
        public string Status { get { return Quantity == 0 ? "Sem estoque" : Quantity <= Minimum ? "Estoque baixo" : "Em dia"; } }
        public string Label { get { return Name + "  ·  " + Code; } }
        public override string ToString() { return Label; }
    }

    public sealed class Movement
    {
        public string ItemId, Name, Code, Note;
        public DateTime Utc;
        public int Delta, Balance;
    }

    public sealed class StockData
    {
        public readonly List<Item> Items = new List<Item>();
        public readonly List<Movement> History = new List<Movement>();
    }

    public sealed class StockStore
    {
        private readonly string path;
        public StockData Data { get; private set; }

        public StockStore(string path)
        {
            this.path = path;
            if (!File.Exists(path) && File.Exists(path + ".bak"))
                throw new IOException("Banco principal ausente. Há uma cópia de segurança em " + path + ".bak");
            using (var db = new Database(path))
            {
                db.Execute("BEGIN IMMEDIATE");
                int version = db.Scalar("PRAGMA user_version");
                if (version == 0 && db.Scalar("SELECT COUNT(*) FROM sqlite_master") == 0)
                    CreateSchema(db);
                else if ((version != 1 && version != 2) || db.Scalar("PRAGMA application_id") != 1095520088)
                    throw new InvalidDataException("Este banco é incompatível com esta versão do Almox.");
                else if (version == 1)
                    CreateMovements(db, true);
                Data = Load(db);
                db.Execute("COMMIT");
            }
        }

        private static void CreateSchema(Database db)
        {
            db.Execute(@"CREATE TABLE itens (
                id TEXT NOT NULL PRIMARY KEY,
                nome TEXT NOT NULL CHECK(length(trim(nome)) > 0),
                codigo TEXT NOT NULL COLLATE NOCASE CHECK(length(trim(codigo)) > 0),
                categoria TEXT NOT NULL,
                minimo INTEGER NOT NULL CHECK(typeof(minimo)='integer' AND minimo BETWEEN 0 AND 2147483647),
                saldo INTEGER NOT NULL DEFAULT 0 CHECK(typeof(saldo)='integer' AND saldo BETWEEN 0 AND 2147483647),
                arquivado INTEGER NOT NULL DEFAULT 0 CHECK(arquivado IN (0,1)),
                CHECK(arquivado=0 OR saldo=0))");
            db.Execute("CREATE UNIQUE INDEX itens_codigo_ativo ON itens(codigo) WHERE arquivado=0");
            db.Execute("PRAGMA application_id=1095520088");
            CreateMovements(db, false);
        }

        private static void CreateMovements(Database db, bool upgrade)
        {
            if (upgrade)
                db.Execute("ALTER TABLE movimentacoes RENAME TO movimentacoes_v1");
            db.Execute(@"CREATE TABLE movimentacoes (
                id INTEGER PRIMARY KEY,
                item_id TEXT REFERENCES itens(id) ON DELETE SET NULL,
                id_original TEXT NOT NULL,
                nome_item TEXT NOT NULL,
                codigo_item TEXT NOT NULL,
                data_utc TEXT NOT NULL,
                variacao INTEGER NOT NULL CHECK(typeof(variacao)='integer' AND variacao<>0),
                saldo_apos INTEGER NOT NULL CHECK(typeof(saldo_apos)='integer' AND saldo_apos BETWEEN 0 AND 2147483647),
                observacao TEXT NOT NULL)");
            if (upgrade)
            {
                // Copia os saldos históricos antes de instalar os gatilhos de movimentação.
                db.Execute(@"INSERT INTO movimentacoes(id,item_id,id_original,nome_item,codigo_item,data_utc,variacao,saldo_apos,observacao)
                    SELECT id,item_id,item_id,nome_item,codigo_item,data_utc,variacao,saldo_apos,observacao FROM movimentacoes_v1");
                db.Execute("DROP TABLE movimentacoes_v1");
            }
            db.Execute("CREATE INDEX movimentacoes_item ON movimentacoes(item_id,id)");
            db.Execute(@"CREATE TRIGGER validar_movimentacao BEFORE INSERT ON movimentacoes
                WHEN NEW.id_original<>NEW.item_id OR NOT EXISTS (SELECT 1 FROM itens WHERE id=NEW.item_id AND arquivado=0 AND saldo+NEW.variacao=NEW.saldo_apos)
                BEGIN SELECT RAISE(ABORT,'Movimentação incompatível com o saldo do item'); END");
            db.Execute(@"CREATE TRIGGER atualizar_saldo AFTER INSERT ON movimentacoes
                BEGIN UPDATE itens SET saldo=NEW.saldo_apos WHERE id=NEW.item_id; END");
            db.Execute("PRAGMA user_version=2");
        }

        private static StockData Load(Database db)
        {
            var data = new StockData();
            using (var q = db.Prepare("SELECT id,nome,codigo,categoria,minimo,saldo,arquivado FROM itens ORDER BY rowid DESC"))
                while (q.Read())
                    data.Items.Add(new Item { Id=q.Text(0), Name=q.Text(1), Code=q.Text(2), Category=q.Text(3),
                        Minimum=q.Number(4), Quantity=q.Number(5), Archived=q.Number(6)!=0 });
            using (var q = db.Prepare("SELECT id_original,nome_item,codigo_item,data_utc,variacao,saldo_apos,observacao FROM movimentacoes ORDER BY id DESC"))
                while (q.Read())
                    data.History.Add(new Movement { ItemId=q.Text(0), Name=q.Text(1), Code=q.Text(2),
                        Utc=DateTime.ParseExact(q.Text(3),"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind),
                        Delta=q.Number(4), Balance=q.Number(5), Note=q.Text(6) });
            return data;
        }

        private void Write(Action<Database> change)
        {
            using (var db = new Database(path))
            {
                db.Execute("BEGIN IMMEDIATE");
                change(db);
                StockData next = Load(db);
                // A segunda conexão enxerga a versão confirmada anterior à alteração.
                using (var previous = new Database(path)) previous.BackupTo(path + ".bak");
                db.Execute("COMMIT");
                Data = next;
            }
        }

        private static string Field(string value, int limit, string label)
        {
            value = (value ?? "").Trim();
            if (value.Length > limit) throw new ArgumentException(label + " excede o limite de " + limit + " caracteres.");
            return value;
        }

        private static string ComparisonText(string value)
        {
            return Regex.Replace(value.Trim(), @"\s+", " ").Normalize();
        }

        private static bool SameDescription(Statement row, string name, string category)
        {
            return String.Equals(ComparisonText(row.Text(0)), name, StringComparison.OrdinalIgnoreCase)
                && String.Equals(ComparisonText(row.Text(1)), category, StringComparison.OrdinalIgnoreCase);
        }

        private static void CheckDuplicate(Database db, string id, string name, string category)
        {
            name = ComparisonText(name);
            category = ComparisonText(category);
            if (id != null)
            {
                // Permite editar saldo mínimo ou código de cadastros anteriores com nomes repetidos.
                using (var current = db.Prepare("SELECT nome,categoria FROM itens WHERE id=? AND arquivado=0", id))
                    if (current.Read() && SameDescription(current, name, category)) return;
            }
            using (var rows = db.Prepare("SELECT nome,categoria,codigo FROM itens WHERE arquivado=0 AND id<>?", id ?? ""))
            {
                while (rows.Read())
                    if (SameDescription(rows, name, category))
                        throw new ArgumentException("Este item já existe. O cadastro com esse nome e categoria usa o código " + rows.Text(2) + ".");
            }
        }

        public string Put(string id, string name, string code, string category, int minimum, int initial)
        {
            name = Field(name, 80, "Nome");
            code = Field(code, 30, "Código").ToUpperInvariant();
            category = Field(category, 45, "Categoria");
            if (category.Length == 0) category = "Geral";
            if (name.Length == 0) throw new ArgumentException("Informe o nome do item.");
            if (minimum < 0 || initial < 0) throw new ArgumentException("As quantidades devem ser positivas ou zero.");
            string itemId = id ?? Guid.NewGuid().ToString("N");
            Write(delegate(Database db)
            {
                CheckDuplicate(db, id, name, category);
                if (code.Length == 0)
                {
                    int n = 1;
                    do { code = "IT-" + (n++).ToString("000"); }
                    while (db.Scalar("SELECT EXISTS(SELECT 1 FROM itens WHERE codigo=?)", code) != 0);
                }
                if (db.Scalar("SELECT EXISTS(SELECT 1 FROM itens WHERE codigo=? AND arquivado=0 AND id<>?)", code, itemId) != 0)
                    throw new ArgumentException("Já existe um item com o código " + code + ". Escolha outro código.");
                if (id == null)
                {
                    db.Execute("INSERT INTO itens(id,nome,codigo,categoria,minimo) VALUES (?,?,?,?,?)", itemId,name,code,category,minimum);
                    if (initial > 0) Record(db,itemId,initial,"Saldo inicial");
                }
                else
                {
                    db.Execute("UPDATE itens SET nome=?,codigo=?,categoria=?,minimo=? WHERE id=? AND arquivado=0",name,code,category,minimum,id);
                    if (db.Scalar("SELECT changes()") != 1) throw new ArgumentException("Selecione um item ativo.");
                }
            });
            return itemId;
        }

        private static void Record(Database db, string id, int delta, string note)
        {
            if (id == null) throw new ArgumentException("Selecione um item ativo.");
            int current;
            using (var q = db.Prepare("SELECT saldo FROM itens WHERE id=? AND arquivado=0",id))
            {
                if (!q.Read()) throw new ArgumentException("Selecione um item ativo.");
                current = q.Number(0);
            }
            long balance = (long)current + delta;
            if (balance < 0) throw new ArgumentException("Saldo insuficiente. Há " + current + " un. disponíveis.");
            if (balance > Int32.MaxValue) throw new ArgumentException("A quantidade excede o limite por item.");
            db.Execute(@"INSERT INTO movimentacoes(item_id,id_original,nome_item,codigo_item,data_utc,variacao,saldo_apos,observacao)
                SELECT id,id,nome,codigo,?,?,?,? FROM itens WHERE id=?",DateTime.UtcNow.ToString("O",CultureInfo.InvariantCulture),delta,(int)balance,note,id);
        }

        public void Move(string id, int units, bool entry, string note)
        {
            if (units < 1) throw new ArgumentException("Informe uma quantidade maior que zero.");
            Write(db => Record(db,id,entry ? units : -units,Field(note,160,"Observação")));
        }

        public void Archive(string id)
        {
            Write(delegate(Database db)
            {
                db.Execute("UPDATE itens SET arquivado=1 WHERE id=? AND saldo=0 AND arquivado=0",id ?? "");
                if (db.Scalar("SELECT changes()") != 1) throw new ArgumentException("Selecione um item ativo com saldo zero para arquivar.");
            });
        }

        public void Delete(Item confirmed)
        {
            Write(delegate(Database db)
            {
                if (db.Scalar(@"SELECT EXISTS(SELECT 1 FROM itens WHERE id=? AND nome=? AND codigo=?
                        AND saldo=? AND arquivado=0)", confirmed.Id, confirmed.Name, confirmed.Code, confirmed.Quantity) == 0)
                    throw new ArgumentException("O cadastro ou o saldo mudou. Reabra o inventário e confira o item.");
                if (confirmed.Quantity > 0)
                    Record(db, confirmed.Id, -confirmed.Quantity, "Baixa por exclusão do item");
                db.Execute("DELETE FROM itens WHERE id=?", confirmed.Id);
            });
        }
    }
}
