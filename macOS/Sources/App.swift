import SwiftUI
import AppKit

@main struct CentralApp: App {
    @StateObject private var store:Store
    init(){
        if CommandLine.arguments.contains("--self-test"){do{try selfTest();print("Central de OS: testes OK");exit(0)}catch{fputs("\(error)\n",stderr);exit(1)}}
        do{let db=try Database();_store=StateObject(wrappedValue:Store(db))}catch{let alert=NSAlert();alert.messageText="Erro ao abrir a Central de OS";alert.informativeText=error.localizedDescription;alert.runModal();exit(1)}
    }
    var body:some Scene {
        WindowGroup("Central de OS") { RootView().environmentObject(store).frame(minWidth:1050,minHeight:700).onReceive(NotificationCenter.default.publisher(for:NSApplication.willTerminateNotification)){_ in do{_ = try store.db.backup()}catch{NSLog("Falha no backup: %@",error.localizedDescription)}} }
        .commands {CommandGroup(replacing:.newItem){} }
    }
}
struct RootView:View {
    @EnvironmentObject var store:Store
    var body:some View{Group{if store.user==nil{LoginView()}else{MainView()}}.alert("Central de OS",isPresented:Binding(get:{!store.message.isEmpty},set:{if !$0{store.message=""}})){Button("OK"){store.message=""}}message:{Text(store.message)}}
}
struct LoginView:View {
    @EnvironmentObject var store:Store
    @State var login="admin";@State var password="";@State var confirm=""
    var body:some View {
        VStack(spacing:18){Image(systemName:"wrench.and.screwdriver.fill").font(.system(size:44)).foregroundStyle(.blue)
            Text("Central de OS").font(.largeTitle.bold())
            Text(store.needsSetup ? "Crie a senha do administrador local":"Entre para acessar seus serviços").foregroundStyle(.secondary)
            TextField("Usuário",text:$login).disabled(store.needsSetup)
            SecureField(store.needsSetup ? "Senha de pelo menos 12 caracteres":"Senha",text:$password)
            if store.needsSetup{SecureField("Confirmar senha",text:$confirm)}
            Button(store.needsSetup ? "Criar administrador":"Entrar") {store.run{
                if store.needsSetup{guard password==confirm else{throw Failure("As senhas não conferem.")};try store.setup(password)}
                try store.login(login,password);password="";confirm=""
            }}.buttonStyle(.borderedProminent).keyboardShortcut(.defaultAction)
            Text("Dados locais • SQLite • macOS").font(.caption).foregroundStyle(.secondary)
        }.textFieldStyle(.roundedBorder).padding(40).frame(width:440)
    }
}
struct MainView:View {
    @EnvironmentObject var store:Store
    @State var section="Dashboard"
    var body:some View {
        NavigationSplitView {
            List(selection:$section){Text("CENTRAL DE OS").font(.headline).padding(.vertical)
                Label("Dashboard",systemImage:"chart.bar").tag("Dashboard")
                ForEach(entities.filter{store.admin || $0.table != "users"}){entity in Text(entity.name).tag(entity.table)}
                Text("Configurações").tag("settings")
            }.navigationSplitViewColumnWidth(210)
            VStack(alignment:.leading){Text(store.user?["name"] ?? "").bold();Text(store.user?["role"] ?? "").font(.caption)
                Button("Fazer backup"){store.run{let url=try store.db.backup();store.message="Backup criado: \(url.path)"}}
                Button("Sair da conta"){store.user=nil}
            }.padding()
        } detail:{
            if section=="Dashboard"{DashboardView()}
            else if section=="settings"{SettingsView()}
            else if let entity=entities.first(where:{$0.table==section}){EntityList(entity:entity).id(section)}
        }
    }
}
struct DashboardView:View {
    @EnvironmentObject var store:Store
    @State var rows=[Row]()
    var body:some View {
        ScrollView{VStack(alignment:.leading,spacing:24){Text("Visão geral").font(.largeTitle.bold())
            LazyVGrid(columns:[GridItem(.adaptive(minimum:180))]){ForEach(statuses,id:\.self){status in
                VStack(alignment:.leading){Text(status).foregroundStyle(.secondary);Text("\(rows.filter{$0["status"]==status}.count)").font(.largeTitle.bold())}.frame(maxWidth:.infinity,alignment:.leading).padding().background(.quaternary,in:RoundedRectangle(cornerRadius:12))
            }}
            let month=String(now().prefix(7))
            let completed=rows.filter{$0["status"]=="Finalizada" && $0["finished_at"].hasPrefix(month)}
            Text("Finalizadas no mês: \(completed.count) • Total: \(completed.reduce(0.0){$0+(Double($1["total_value"]) ?? 0)},format:.currency(code:"BRL"))").font(.title3)
            Text("Ordens recentes").font(.title2.bold())
            ForEach(rows.prefix(15)){row in HStack{Text(row["number"]).bold();Text(row["client_name"]);Spacer();Text(row["status"])}.padding(.vertical,6)}
        }.padding(28)}.task{store.run{rows=try store.query(entities[0])}}
    }
}
struct EntityList:View {
    @EnvironmentObject var store:Store
    let entity:Entity
    @State var rows=[Row]();@State var search="";@State var selection:Int64?;@State var editing=false;@State var current:Row?
    var filtered:[Row]{rows.filter{search.isEmpty || $0.values.filter{$0.key != "password_hash"}.contains{$0.value.localizedCaseInsensitiveContains(search)}}}
    var body:some View {
        VStack(alignment:.leading,spacing:16){HStack{Text(entity.name).font(.largeTitle.bold());Spacer();Button("Novo",systemImage:"plus"){current=nil;editing=true}.buttonStyle(.borderedProminent)}
            TextField("Pesquisar…",text:$search).textFieldStyle(.roundedBorder)
            Table(filtered,selection:$selection){
                TableColumn(entity.table=="work_orders" ? "OS":"Nome"){r in Text(entity.table=="work_orders" ? r["number"]:(r["name"].isEmpty ? r["description"]:r["name"]))}
                TableColumn(entity.table=="work_orders" ? "Cliente":"Detalhes"){r in Text(entity.table=="work_orders" ? r["client_name"]:(r["phone"].isEmpty ? r["model"]:r["phone"]))}
                TableColumn(entity.table=="work_orders" ? "Status":"Ativo"){r in Text(entity.table=="work_orders" ? r["status"]:(r["active"]=="1" ? "Sim":"Não"))}
            }.contextMenu{Button("Editar selecionado"){edit()}.disabled(selection==nil)}
            HStack{Button("Editar selecionado"){edit()}.disabled(selection==nil)
                if entity.table=="work_orders"{Button("Imprimir / PDF"){if let row=rows.first(where:{$0.id==selection}){store.run{try store.printOrder(row)}}}.disabled(selection==nil)}
                Spacer();Text("\(filtered.count) registros").foregroundStyle(.secondary)
            }
        }.padding(24).task{reload()}.sheet(isPresented:$editing,onDismiss:{reload()}){EditorView(entity:entity,old:current).environmentObject(store)}
    }
    func edit(){guard let row=rows.first(where:{$0.id==selection})else{return};current=row;editing=true}
    func reload(){store.run{rows=try store.query(entity)}}
}
struct EditorView:View {
    @EnvironmentObject var store:Store
    @Environment(\.dismiss) var dismiss
    let entity:Entity;let old:Row?
    @State var values=[String:String]();@State var items=[LineItem]();@State var lookups=[String:[Row]]();@State var history=[Row]();@State var error=""
    func binding(_ key:String)->Binding<String>{Binding(get:{values[key] ?? ""},set:{values[key]=$0;if key=="client_id"{values["equipment_id"]=""}})}
    var body:some View {
        VStack(alignment:.leading){Text("\(old==nil ? "Novo registro":"Editar") • \(entity.name)").font(.title2.bold()).padding()
            TabView{ScrollView{Form{
                if entity.table=="work_orders",let old{LabeledContent("Número",value:old["number"])}
                ForEach(entity.fields){field in
                    if let table=field.lookup {
                        Picker(field.label,selection:binding(field.key)){Text("Selecionar…").tag("");ForEach((lookups[table] ?? []).filter{table != "equipment" || $0["client_id"]==values["client_id"]}){row in Text(row["name"].isEmpty ? row["description"]:row["name"]).tag(String(row.id))}}
                    }else if !field.options.isEmpty {Picker(field.label,selection:binding(field.key)){ForEach(field.options,id:\.self){Text($0).tag($0)}}}
                    else if field.secure{SecureField(field.label,text:binding(field.key))}
                    else{TextField(field.label+(field.required ? " *":""),text:binding(field.key))}
                }
                if entity.table != "work_orders"{Toggle("Ativo",isOn:Binding(get:{values["active"] != "0"},set:{values["active"]=$0 ? "1":"0"}))}
            }.formStyle(.grouped)}.tabItem{Text("Dados")}
                if entity.table=="work_orders" {
                    VStack{ScrollView{VStack{ForEach($items){$item in HStack{
                        Picker("Tipo",selection:$item.kind){ForEach(["Peça","Material","Serviço"],id:\.self){Text($0)}}.frame(width:120)
                        TextField("Descrição",text:$item.text);TextField("Qtd",text:$item.quantity).frame(width:60);TextField("R$ unitário",text:$item.price).frame(width:100)
                        Text(NSDecimalNumber(decimal:item.total).stringValue).frame(width:80)
                        Button(role:.destructive){items.removeAll{$0.id==item.id}}label:{Image(systemName:"trash")}
                    }.padding(6)}}};Button("Adicionar item"){items.append(LineItem())};Text("Total: \(NSDecimalNumber(decimal:items.reduce(0){$0+$1.total}+(money(values["labor_value"] ?? "0") ?? 0)).stringValue)").bold()}.padding().tabItem{Text("Peças e serviços")}
                    List(history){row in VStack(alignment:.leading){Text("\(row["happened_at"]) • \(row["action"]) • \(row["user_name"])").bold();Text(row["description"])}}.tabItem{Text("Histórico")}
                }
            }
            if !error.isEmpty{Text(error).foregroundStyle(.red).padding(.horizontal)}
            HStack{Spacer();Button("Cancelar"){dismiss()}.keyboardShortcut(.cancelAction);Button("Salvar"){do{try store.save(entity,old,values,items);dismiss()}catch{self.error=error.localizedDescription}}.buttonStyle(.borderedProminent).keyboardShortcut(.defaultAction)}.padding()
        }.frame(width:850,height:650).task{load()}
    }
    func load(){do{
        for field in entity.fields {values[field.key]=old?[field.key] ?? field.options.first ?? "";if let table=field.lookup{lookups[table]=try store.db.rows("SELECT * FROM \(table) WHERE active=1 OR id=? ORDER BY id",[old?[field.key]])}}
        values["password"]="";values["active"]=old?["active"] ?? "1"
        if entity.table=="work_orders" {
            values["labor_value"]=old.map{($0["labor_value"]).replacingOccurrences(of:".",with:",")} ?? "0,00"
            if old==nil{values["opened_at"]=now();values["priority"]="Normal"}
            if let old {
                items=try store.db.rows("SELECT * FROM work_order_items WHERE work_order_id=?",[String(old.id)]).map{LineItem(kind:$0["item_type"],text:$0["description"],quantity:$0["quantity"].replacingOccurrences(of:".",with:","),price:$0["unit_value"].replacingOccurrences(of:".",with:","))}
                history=try store.db.rows("SELECT h.*,u.name user_name FROM work_order_history h LEFT JOIN users u ON u.id=h.user_id WHERE work_order_id=? ORDER BY h.id DESC",[String(old.id)])
            }
        }
    }catch{self.error=error.localizedDescription}}
}
struct SettingsView:View {
    @EnvironmentObject var store:Store
    @State var company=[String:String]();@State var current="";@State var password="";@State var confirm=""
    let keys=[("company_name","Empresa"),("company_document","CPF/CNPJ"),("company_phone","Telefone"),("company_email","E-mail"),("company_address","Endereço")]
    var body:some View{Form{
        if store.admin{Section("Empresa"){ForEach(keys,id:\.0){key,label in TextField(label,text:Binding(get:{company[key] ?? ""},set:{company[key]=$0}))};Button("Salvar empresa"){store.run{guard store.admin else{throw Failure("Acesso restrito.")};try store.db.transaction{for (key,_) in keys{try store.db.exec("UPDATE settings SET value=? WHERE key=?",[company[key],key])}};store.message="Configurações salvas."}}}}
        Section("Minha senha"){SecureField("Senha atual",text:$current);SecureField("Nova senha",text:$password);SecureField("Confirmar",text:$confirm);Button("Alterar senha"){store.run{
            guard let user=store.user,let hash=try store.db.rows("SELECT password_hash FROM users WHERE id=?",[String(user.id)]).first?["password_hash"],Password.verify(current,hash) else{throw Failure("Senha atual incorreta.")}
            try Password.validate(password);guard password==confirm else{throw Failure("As senhas não conferem.")}
            try store.db.exec("UPDATE users SET password_hash=? WHERE id=?",[try Password.hash(password),String(user.id)]);current="";password="";confirm="";store.message="Senha alterada."
        }}}
        Section("Dados e backups"){Text(store.db.path.path).textSelection(.enabled);Button("Abrir pasta de dados"){NSWorkspace.shared.open(store.db.folder)};Text("Backups ao sair e sob demanda. Retenção de 30 dias.").foregroundStyle(.secondary)}
    }.formStyle(.grouped).navigationTitle("Configurações").task{for (key,_) in keys{company[key]=store.db.setting(key)}}}
}
