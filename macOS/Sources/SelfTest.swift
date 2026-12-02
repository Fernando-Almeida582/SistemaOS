import Foundation
func selfTest()throws {
    let folder=FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString);defer{try? FileManager.default.removeItem(at:folder)}
    let db=try Database(folder:folder);let store=Store(db)
    func check(_ condition:Bool,_ message:String)throws{if !condition{throw Failure(message)}}
    let p="Senha-de-teste-2026";try store.setup(p);try store.login("admin",p)
    try check(store.admin,"Login administrador")
    let hash=try Password.hash(p);try check(Password.verify(p,hash) && !Password.verify("errada",hash),"PBKDF2")
    // Deterministic cross-platform PBKDF2/SHA-256 vector, also accepted by .NET.
    let salt=Data((0..<16).map{UInt8($0)})
    try check(Password.derive("test-password",salt).base64EncodedString()=="GdJswUWDkqhc1Q9SKfvPZgodbinA5xe1pnkCy5g0TlE=","PBKDF2 .NET vector")
    try store.save(entities[1],nil,["name":"Cliente de teste","active":"1"],[])
    let client=try db.rows("SELECT * FROM clients")[0]
    var v=["client_id":String(client.id),"opened_at":now(),"status":"Em andamento","priority":"Normal","labor_value":"10,50"]
    try store.save(entities[0],nil,v,[LineItem(kind:"Peça",text:"Peça teste",quantity:"2",price:"3,25")])
    let order=try db.rows("SELECT * FROM work_orders")[0]
    try check(order["total_value"]=="17.0" && !order["started_at"].isEmpty,"Totais da OS")
    v["status"]="Finalizada";try store.save(entities[0],order,v,[])
    try check(!(try db.rows("SELECT * FROM work_orders")[0])["finished_at"].isEmpty,"Finalização")
    try check(try db.rows("SELECT * FROM work_order_history").count==2,"Histórico")
    do{try db.transaction{try db.exec("INSERT INTO clients(name) VALUES('rollback')");throw Failure("rollback")}}catch{}
    try check(try db.rows("SELECT * FROM clients WHERE name='rollback'").isEmpty,"Rollback")
    let backup=try db.backup();try check(FileManager.default.fileExists(atPath:backup.path),"Backup")
    let restored=try Database(folder:folder.appendingPathComponent("restored"))
    // Verify backup using sqlite integrity and content, without touching user data.
    try restored.exec("ATTACH DATABASE ? AS snapshot",[backup.path])
    try check(try restored.rows("SELECT * FROM snapshot.work_orders").count==1,"Conteúdo do backup")
    try check(try db.rows("PRAGMA integrity_check").first?.values.values.first=="ok","Integridade")
    try store.save(entities[4],nil,["name":"Técnico","login":"tecnico","password":p,"role":"Técnico","active":"1"],[])
    store.user=nil;try store.login("tecnico",p)
    do{try store.save(entities[4],nil,["name":"invasor","login":"invasor","password":p,"role":"Administrador"],[]);throw Failure("Permissão incorreta")}catch let e as Failure{try check(e.message=="Acesso restrito.","Restrição de perfil")}
}
