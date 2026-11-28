const modules = [
  ['TV1', 'Catalog & tài khoản', 'features/catalog'],
  ['TV2', 'Build PC', 'features/build-pc'],
  ['TV3', 'Giỏ hàng & thanh toán', 'features/checkout'],
  ['TV4', 'Theo dõi đơn hàng', 'features/orders'],
  ['TV5', 'Quản trị', 'features/admin'],
]

function App() {
  return (
    <main className="min-h-screen bg-slate-950 px-5 py-16 text-slate-100">
      <div className="mx-auto max-w-5xl">
        <p className="text-sm font-bold uppercase tracking-[0.2em] text-blue-400">Monorepo scaffold · .NET 10 + React</p>
        <h1 className="mt-4 text-4xl font-black tracking-tight sm:text-5xl">ElectroShop</h1>
        <p className="mt-4 max-w-2xl leading-7 text-slate-300">
          Khung làm việc chung đã sẵn sàng. Mỗi thành viên triển khai feature của mình theo
          <code className="mx-1 rounded bg-slate-800 px-2 py-1 text-blue-200">AI_RULES.md</code>
          và hợp đồng API dùng chung.
        </p>
        <div className="mt-10 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {modules.map(([member, title, folder]) => (
            <article key={member} className="rounded-2xl border border-slate-800 bg-slate-900 p-5">
              <p className="text-xs font-bold uppercase tracking-widest text-blue-400">{member}</p>
              <h2 className="mt-2 text-lg font-bold">{title}</h2>
              <p className="mt-2 font-mono text-xs text-slate-400">{folder}</p>
            </article>
          ))}
        </div>
        <a href="http://localhost:5247/swagger" className="mt-8 inline-flex rounded-xl bg-blue-600 px-5 py-3 font-bold hover:bg-blue-500">
          Mở Swagger API
        </a>
      </div>
    </main>
  )
}

export default App
