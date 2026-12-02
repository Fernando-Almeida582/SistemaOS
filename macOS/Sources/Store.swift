import SwiftUI
import AppKit

let statuses=["Aberta","Em andamento","Aguardando peça","Aguardando cliente","Finalizada","Cancelada"]
struct Field: Identifiable {
    let key:String;let label:String;var required=false;var options:[String]=[];var lookup:String?=nil;var secure=false
    var id:String{key}
}
struct Entity: Identifiable {
    let table:String;let name:String;let fields:[Field]
    var id:String{table}
}
let entities=[
    Entity(table:"work_orders",name:"Ordens de Serviço",fields:[Field(key:"client_id",label:"Cliente",required:true,lookup:"clients"),Field(key:"equipment_id",label:"Equipamento",lookup:"equipment"),Field(key:"technician_id",label:"Técnico",lookup:"technicians"),Field(key:"opened_at",label:"Abertura (ISO 8601)",required:true),Field(key:"status",label:"Status",options:statuses),Field(key:"priority",label:"Prioridade",options:["Baixa","Normal","Alta","Urgente"]),Field(key:"reported_issue",label:"Defeito relatado"),Field(key:"diagnosis",label:"Diagnóstico"),Field(key:"work_performed",label:"Serviço executado"),Field(key:"notes",label:"Observações"),Field(key:"labor_value",label:"Mão de obra (R$)",required:true)]),
    Entity(table:"clients",name:"Clientes",fields:[Field(key:"name",label:"Nome",required:true),Field(key:"corporate_name",label:"Razão social"),Field(key:"document",label:"CPF/CNPJ"),Field(key:"phone",label:"Telefone"),Field(key:"email",label:"E-mail"),Field(key:"address",label:"Endereço"),Field(key:"city",label:"Cidade"),Field(key:"notes",label:"Observações")]),
    Entity(table:"equipment",name:"Equipamentos",fields:[Field(key:"client_id",label:"Cliente",required:true,lookup:"clients"),Field(key:"description",label:"Descrição",required:true),Field(key:"brand",label:"Marca"),Field(key:"model",label:"Modelo"),Field(key:"serial_number",label:"Número de série"),Field(key:"asset_tag",label:"Patrimônio"),Field(key:"notes",label:"Observações")]),
    Entity(table:"technicians",name:"Técnicos",fields:[Field(key:"name",label:"Nome",required:true),Field(key:"phone",label:"Telefone"),Field(key:"email",label:"E-mail")]),
    Entity(table:"users",name:"Usuários",fields:[Field(key:"name",label:"Nome",required:true),Field(key:"login",label:"Usuário",required:true),Field(key:"password",label:"Senha (em branco mantém a atual)",secure:true),Field(key:"role",label:"Perfil",options:["Administrador","Atendente","Técnico"])])
]
struct LineItem:Identifiable {
    var id=UUID();var kind="Peça";var text="";var quantity="1";var price="0,00"
    var total:Decimal{(money(quantity) ?? 0)*(money(price) ?? 0)}
}
final class Store:ObservableObject {
    let db:Database
    @Published var user:Row?
    @Published var revision=0
    @Published var message=""
    init(_ db:Database){self.db=db}
    var admin:Bool{user?["role"]=="Administrador"}
    var needsSetup:Bool {
        if (try? db.rows("SELECT id FROM users").isEmpty)==true{return true}
        if let h=try? db.rows("SELECT password_hash FROM users WHERE login='admin' AND role='Administrador' AND active=1").first?["password_hash"] {return Password.verify("admin123",h)}
        return false
    }
    func run(_ body:()throws->Void){do{try body();revision+=1}catch{message=error.localizedDescription}}
    func login(_ login:String,_ password:String)throws {
        guard password != "admin123",password != "123456",let row=try db.rows("SELECT * FROM users WHERE login=? AND active=1",[login.trimmingCharacters(in:.whitespaces)]).first,Password.verify(password,row["password_hash"]) else{throw Failure("Usuário ou senha incorretos.")};user=row
    }
    func setup(_ password:String)throws {
        try Password.validate(password)
        try db.transaction {
            guard needsSetup else{throw Failure("Administrador já configurado.")}
            let hash=try Password.hash(password)
            if try db.rows("SELECT id FROM users").isEmpty {try db.exec("INSERT INTO users(name,login,password_hash,role) VALUES('Administrador','admin',?,'Administrador')",[hash])}
            else{try db.exec("UPDATE users SET password_hash=? WHERE login='admin' AND role='Administrador' AND active=1",[hash])}
        }
    }
    func query(_ entity:Entity)throws->[Row] {
        if entity.table=="users" && !admin{throw Failure("Acesso restrito ao administrador.")}
        if entity.table=="work_orders" {return try db.rows("SELECT w.*,c.name client_name FROM work_orders w JOIN clients c ON c.id=w.client_id ORDER BY w.id DESC")}
        return try db.rows("SELECT * FROM \(entity.table) ORDER BY id DESC")
    }
    func save(_ entity:Entity,_ old:Row?,_ values:[String:String],_ items:[LineItem])throws {
        guard user != nil else{throw Failure("Entre novamente.")}
        if entity.table=="users" && !admin{throw Failure("Acesso restrito.")}
        for field in entity.fields where field.required {if values[field.key,default:""].trimmingCharacters(in:.whitespacesAndNewlines).isEmpty{throw Failure("Informe \(field.label).")}}
        try db.transaction {
            var v=values;v.removeValue(forKey:"password")
            if entity.table != "work_orders"{v["active"]=values["active"] ?? "1"}
            if entity.table=="users" {
                if old==nil || !(values["password"] ?? "").isEmpty {try Password.validate(values["password"] ?? "");v["password_hash"]=try Password.hash(values["password"] ?? "")}
                if let old,old["role"]=="Administrador",old["active"]=="1",(v["role"] != "Administrador" || v["active"] != "1") {
                    guard try db.rows("SELECT id FROM users WHERE role='Administrador' AND active=1 AND id<>?",[String(old.id)]).count>0 else{throw Failure("Mantenha pelo menos um administrador ativo.")}
                }
                if old?.id==user?.id && (v["active"] != "1" || v["role"] != "Administrador"){throw Failure("Altere seu próprio perfil usando outro administrador.")}
            }
            if entity.table=="work_orders" {
                guard let labor=money(v["labor_value"] ?? ""),labor>=0 else{throw Failure("Mão de obra inválida.")}
                guard ISO8601DateFormatter().date(from:v["opened_at"] ?? "") != nil else{throw Failure("Use a data de abertura no formato 2026-12-01T10:00:00Z.")}
                var parts:Decimal=0
                for item in items {
                    guard !item.text.trimmingCharacters(in:.whitespaces).isEmpty,let q=money(item.quantity),let price=money(item.price),q>0,price>=0 else{throw Failure("Preencha a descrição, quantidade positiva e preço de cada item.")};parts+=q*price
                }
                if let eq=v["equipment_id"],!eq.isEmpty {
                    guard try db.rows("SELECT id FROM equipment WHERE id=? AND client_id=?",[eq,v["client_id"]]).count==1 else{throw Failure("O equipamento não pertence ao cliente selecionado.")}
                }
                v["labor_value"]="\(labor)";v["parts_value"]="\(parts)";v["total_value"]="\(parts+labor)";v["updated_at"]=now()
                if v["status"]=="Em andamento" && (old?["started_at"] ?? "").isEmpty{v["started_at"]=now()}
                v["finished_at"]=v["status"]=="Finalizada" ? ((old?["finished_at"] ?? "").isEmpty ? now():old!["finished_at"]):""
                if old==nil {
                    let year=Calendar.current.component(.year,from:Date())
                    let last=try db.rows("SELECT MAX(CAST(substr(number,6) AS INTEGER)) n FROM work_orders WHERE number LIKE ?",["\(year)/%"]).first?["n"] ?? "0"
                    v["number"]=String(format:"%d/%06d",year,(Int(last) ?? 0)+1);v["created_by"]=String(user!.id)
                }
            }
            let keys=v.keys.sorted();let params:[String?]=keys.map{key in
                let text=v[key]!
                return text.isEmpty && (key.hasSuffix("_id") || key=="finished_at") ? nil:text
            }
            let id:Int64
            if let old {try db.exec("UPDATE \(entity.table) SET \(keys.map{"\($0)=?"}.joined(separator:",")) WHERE id=?",params+[String(old.id)]);id=old.id}
            else{id=try db.exec("INSERT INTO \(entity.table)(\(keys.joined(separator:","))) VALUES(\(keys.map{_ in "?"}.joined(separator:",")))",params)}
            if entity.table=="work_orders" {
                try db.exec("DELETE FROM work_order_items WHERE work_order_id=?",[String(id)])
                for item in items {try db.exec("INSERT INTO work_order_items(work_order_id,item_type,description,quantity,unit_value,total_value) VALUES(?,?,?,?,?,?)",[String(id),item.kind,item.text,"\(money(item.quantity)!)","\(money(item.price)!)","\(item.total)"])}
                try db.exec("INSERT INTO work_order_history(work_order_id,user_id,happened_at,action,description) VALUES(?,?,?,?,?)",[String(id),String(user!.id),now(),old==nil ? "Criação":"Alteração","Status: \(v["status"] ?? "")"])
            }
        }
    }
    func printOrder(_ row:Row)throws {
        guard let data=try db.rows("SELECT w.*,c.name client_name,c.phone client_phone,c.document client_document,e.description equipment_name,e.serial_number,t.name technician_name FROM work_orders w JOIN clients c ON c.id=w.client_id LEFT JOIN equipment e ON e.id=w.equipment_id LEFT JOIN technicians t ON t.id=w.technician_id WHERE w.id=?",[String(row.id)]).first else{return}
        func esc(_ s:String)->String{s.replacingOccurrences(of:"&",with:"&amp;").replacingOccurrences(of:"<",with:"&lt;").replacingOccurrences(of:">",with:"&gt;").replacingOccurrences(of:"\"",with:"&quot;")}
        let items=try db.rows("SELECT * FROM work_order_items WHERE work_order_id=?",[String(row.id)])
        var html="<html><meta charset='utf-8'><title>OS \(esc(data["number"]))</title><style>body{font:15px system-ui;margin:40px}td,th{padding:10px;border-bottom:1px solid #ccc}table{width:100%}p{white-space:pre-wrap}@media print{button{display:none}}</style><button onclick='print()'>Imprimir / Salvar PDF</button><h1>\(esc(db.setting("company_name")))</h1>"
        for key in ["company_document","company_phone","company_email","company_address"]{html+="<p>\(esc(db.setting(key)))</p>"}
        html+="<h2>Ordem de Serviço \(esc(data["number"]))</h2>"
        for (key,label) in [("client_name","Cliente"),("client_phone","Telefone"),("client_document","CPF/CNPJ"),("equipment_name","Equipamento"),("serial_number","Série"),("technician_name","Técnico"),("opened_at","Abertura"),("status","Status"),("priority","Prioridade"),("reported_issue","Defeito relatado"),("diagnosis","Diagnóstico"),("work_performed","Serviço executado"),("notes","Observações")] {html+="<p><b>\(label):</b> \(esc(data[key]))</p>"}
        html+="<table><tr><th>Tipo</th><th>Descrição</th><th>Qtd</th><th>Valor unitário</th><th>Total</th></tr>"
        for item in items {html+="<tr>"+["item_type","description","quantity","unit_value","total_value"].map{"<td>\(esc(item[$0]))</td>"}.joined()+"</tr>"}
        html+="</table><p>Mão de obra: R$ \(esc(data["labor_value"]))</p><p>Itens: R$ \(esc(data["parts_value"]))</p><h2>Total: R$ \(esc(data["total_value"]))</h2><br><p>________________________　　　________________________<br>Técnico　　　　　　　　　　　Cliente</p></html>"
        let dir=db.folder.appendingPathComponent("Relatorios");try FileManager.default.createDirectory(at:dir,withIntermediateDirectories:true)
        let url=dir.appendingPathComponent("OS-\(row.id).html");try html.write(to:url,atomically:true,encoding:.utf8);NSWorkspace.shared.open(url)
    }
}
