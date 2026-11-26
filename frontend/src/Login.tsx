import { useState, type FormEvent, type ReactNode } from "react";

const CORREO = "demo@virtualwallet.com";
const CLAVE = "Wallet123";

export default function Login({ children }: { children: ReactNode }) {
  const [sesion, setSesion] = useState(
    () => sessionStorage.getItem("vw_demo") === "activa"
  );
  const [correo, setCorreo] = useState("");
  const [clave, setClave] = useState("");
  const [error, setError] = useState("");

  function ingresar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();

    if (correo.trim().toLowerCase() !== CORREO || clave !== CLAVE) {
      setError("Correo o contraseña incorrectos");
      return;
    }

    sessionStorage.setItem("vw_demo", "activa");
    setClave("");
    setError("");
    setSesion(true);
  }

  function salir() {
    sessionStorage.removeItem("vw_demo");
    setSesion(false);
    setCorreo("");
    setClave("");
  }

  if (sesion) {
    return (
      <>
        <div style={{ display: "flex", justifyContent: "flex-end", padding: 12 }}>
          <button onClick={salir}>Cerrar sesión</button>
        </div>
        {children}
      </>
    );
  }

  return (
    <main style={{
      minHeight: "100vh", display: "grid", placeItems: "center",
      background: "#0f172a", fontFamily: "Arial, sans-serif", padding: 20,
      boxSizing: "border-box"
    }}>
      <form onSubmit={ingresar} style={{
        background: "white", color: "#172033", padding: 32,
        borderRadius: 20, width: "100%", maxWidth: 380,
        boxSizing: "border-box", display: "grid", gap: 16
      }}>
        <div>
          <h1 style={{ margin: "0 0 8px" }}>Virtual Wallet</h1>
          <p style={{ margin: 0, color: "#64748b" }}>
            Inicia sesión para consultar tu billetera.
          </p>
        </div>

        <label>
          Correo electrónico
          <input type="email" required value={correo}
            onChange={e => setCorreo(e.target.value)}
            style={campo} autoComplete="username" />
        </label>

        <label>
          Contraseña
          <input type="password" required value={clave}
            onChange={e => setClave(e.target.value)}
            style={campo} autoComplete="current-password" />
        </label>

        {error && <p role="alert" style={{ color: "#b91c1c", margin: 0 }}>{error}</p>}

        <button type="submit" style={{
          background: "#2563eb", color: "white", border: 0,
          borderRadius: 10, padding: 14, fontWeight: 700, cursor: "pointer"
        }}>
          Iniciar sesión
        </button>
        <small style={{ color: "#64748b" }}>Acceso de demostración</small>
      </form>
    </main>
  );
}

const campo = {
  display: "block", width: "100%", padding: 12, marginTop: 6,
  border: "1px solid #cbd5e1", borderRadius: 8,
  boxSizing: "border-box" as const, fontSize: 16
};