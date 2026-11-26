import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import "./App.css";

const cuentaId = "db09e71f-5a34-4b68-a718-9cf738bf9d8d";
const api = `/api/cuentas/${cuentaId}`;

const pesos = new Intl.NumberFormat("es-CO", {
  style: "currency",
  currency: "COP",
  maximumFractionDigits: 2,
});

type Operacion = "ingresos" | "retiros" | "envios";

type Cuenta = {
  id: string;
  nombre: string;
};

type Movimiento = {
  id: string;
  tipo: string;
  monto: number;
  descripcion: string;
  categoria: string;
  fecha: string;
};

const nombres: Record<Operacion, string> = {
  ingresos: "Ingresar",
  retiros: "Retirar",
  envios: "Enviar",
};

async function consultar<T>(ruta: string): Promise<T> {
  const respuesta = await fetch(ruta);

  if (!respuesta.ok) {
    throw new Error(`Error al consultar la API (${respuesta.status}).`);
  }

  return respuesta.json();
}

export default function App() {
  const [ahorro, setAhorro] = useState<number | null>(null);
  const [montoAhorro, setMontoAhorro] = useState("");
  const [errorBolsillo, setErrorBolsillo] = useState("");
  const [mensajeBolsillo, setMensajeBolsillo] = useState("");
  const [accionAhorro, setAccionAhorro] = useState<"depositos" | "retiros">("depositos");
  const [saldo, setSaldo] = useState<number | null>(null);
  const [movimientos, setMovimientos] = useState<Movimiento[]>([]);

  const [operacion, setOperacion] = useState<Operacion>("ingresos");
  const [monto, setMonto] = useState("");
  const [descripcion, setDescripcion] = useState("");
  const [categoria, setCategoria] = useState("");

  const [destino, setDestino] = useState("");
  const [cuentas, setCuentas] = useState<Cuenta[]>([]);
  const [cargandoCuentas, setCargandoCuentas] = useState(true);
  const [errorCuentas, setErrorCuentas] = useState("");

  const [mensaje, setMensaje] = useState("");
  const [error, setError] = useState("");
  const [enviando, setEnviando] = useState(false);

  const cuentaSeleccionada = cuentas.find(
    (cuenta) => cuenta.id === destino
  );

  async function cargarBolsillo() {
    try {
      const datos = await consultar<{ ahorro: number }>(`${api}/bolsillo`);
      setAhorro(datos.ahorro);
      setErrorBolsillo("");
    } catch {
      setAhorro(null);
      setErrorBolsillo("No se pudo consultar el bolsillo. Pulsa Actualizar.");
    }
  }

  async function actualizar() {
    const [datosSaldo, historial] = await Promise.all([
      consultar<{ saldo: number }>(`${api}/saldo`),
      consultar<Movimiento[]>(`${api}/movimientos`),
    ]);

    setSaldo(datosSaldo.saldo);
    setMovimientos(historial);
    await cargarBolsillo();
  }

  async function cargarDestinatarios() {
    setCargandoCuentas(true);
    setErrorCuentas("");

    try {
      const datos = await consultar<Cuenta[]>("/api/cuentas");

      if (!Array.isArray(datos)) {
        throw new Error("La API no devolvió una lista de cuentas.");
      }

      const destinatarios = datos
        .filter((cuenta) => cuenta.id !== cuentaId)
        .sort((a, b) => a.nombre.localeCompare(b.nombre, "es"));

      setCuentas(destinatarios);

      setDestino((actual) =>
        destinatarios.some((cuenta) => cuenta.id === actual)
          ? actual
          : ""
      );
    } catch (e) {
      setCuentas([]);
      setDestino("");
      setErrorCuentas(
        e instanceof Error
          ? e.message
          : "No se pudieron cargar los destinatarios."
      );
    } finally {
      setCargandoCuentas(false);
    }
  }

  useEffect(() => {
    actualizar().catch((e) => setError(e.message));
    void cargarDestinatarios();
  }, []);

  function cambiarOperacion(nueva: Operacion) {
    setOperacion(nueva);
    setMonto("");
    setDescripcion("");
    setCategoria("");
    setDestino("");
    setMensaje("");
    setError("");
  }

  async function registrar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();

    if (enviando) return;

    setMensaje("");
    setError("");

    const valor = Number(monto);

    if (!Number.isFinite(valor) || valor <= 0) {
      setError("Ingresa un monto válido mayor que cero.");
      return;
    }

    if (operacion === "envios" && !cuentaSeleccionada) {
      setError("Selecciona una cuenta destino válida.");
      return;
    }

    if (operacion !== "envios" && !descripcion.trim()) {
      setError("Escribe una descripción.");
      return;
    }

    if (operacion === "retiros" && !categoria.trim()) {
      setError("Escribe una categoría para el retiro.");
      return;
    }

    const datos =
      operacion === "envios"
        ? {
            monto: valor,
            cuentaDestinoId: destino,
          }
        : {
            monto: valor,
            descripcion: descripcion.trim(),
            categoria: categoria.trim(),
          };

    setEnviando(true);

    try {
      let respuesta: Response;

      try {
        respuesta = await fetch(`${api}/${operacion}`, {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
          },
          body: JSON.stringify(datos),
        });
      } catch {
        setError(
          "No se pudo confirmar la operación. Actualiza el saldo y revisa " +
            "el historial antes de intentar nuevamente."
        );
        return;
      }

      if (!respuesta.ok) {
        const datosError = await respuesta.json().catch(() => null);

        setError(
          datosError?.mensaje ??
            datosError?.title ??
            `La API respondió con error ${respuesta.status}. ` +
              "Revisa el historial antes de repetir la operación."
        );
        return;
      }

      if (operacion === "envios" && cuentaSeleccionada) {
        setMensaje(
          `Envío de ${pesos.format(valor)} a ` +
            `${cuentaSeleccionada.nombre} registrado correctamente.`
        );
      } else {
        setMensaje("Operación registrada correctamente.");
      }

      setMonto("");
      setDescripcion("");
      setCategoria("");
      setDestino("");

      try {
        await actualizar();
      } catch {
        setError(
          "La operación fue registrada, pero no se pudo actualizar la pantalla. " +
            "Pulsa Actualizar; no repitas la operación."
        );
      }
    } finally {
      setEnviando(false);
    }
  }
  async function moverBolsillo(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (enviando) return;
    setErrorBolsillo("");
    setMensajeBolsillo("");
    const valor = Number(montoAhorro);
    if (!Number.isFinite(valor) || valor <= 0 || !/^\d+(\.\d{1,2})?$/.test(montoAhorro)) {
      setErrorBolsillo("Ingresa un monto positivo con máximo dos decimales.");
      return;
    }
    setEnviando(true);
    try {
      let respuesta: Response;
      try {
        respuesta = await fetch(`${api}/bolsillo/${accionAhorro}`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ monto: valor }),
        });
      } catch {
        setErrorBolsillo("No se pudo confirmar la operación. Actualiza y revisa el historial antes de repetirla.");
        return;
      }
      if (!respuesta.ok) {
        const datos = await respuesta.json().catch(() => null);
        setErrorBolsillo(datos?.mensaje ?? datos?.title ?? `Error ${respuesta.status}. Revisa el historial antes de repetir.`);
        return;
      }
      setMontoAhorro("");
      setMensajeBolsillo("Movimiento del bolsillo registrado correctamente.");
      try {
        await actualizar();
      } catch {
        setSaldo(null);
        setAhorro(null);
        setErrorBolsillo("El movimiento se registró, pero no se pudo actualizar la pantalla. Pulsa Actualizar; no repitas la operación.");
      }
    } finally {
      setEnviando(false);
    }
  }

  const gastosPorCategoria = movimientos
    .filter((m) => m.tipo === "Gasto" && m.monto > 0)
    .reduce<Record<string, number>>((acumulado, m) => {
      const categoria = m.categoria.trim() || "Sin categoría";

      acumulado[categoria] =
        (acumulado[categoria] ?? 0) + m.monto;

      return acumulado;
    }, Object.create(null) as Record<string, number>);

  const gastos = Object.entries(gastosPorCategoria)
    .sort((a, b) => b[1] - a[1]);

  const totalGastos = gastos.reduce(
    (total, [, monto]) => total + monto,
    0
  );

  const colores = [
    "#6246ea",
    "#20b486",
    "#f5a524",
    "#ef6461",
    "#3891e8",
    "#d65db1",
  ];

  let porcentajeAcumulado = 0;

  const segmentos = gastos.map(([, monto], indice) => {
    const inicio = porcentajeAcumulado;
    porcentajeAcumulado += (monto / totalGastos) * 100;

    return `${colores[indice % colores.length]} ${inicio}% ${porcentajeAcumulado}%`;
  });

  const fondoGrafica =
    totalGastos > 0
      ? `conic-gradient(${segmentos.join(", ")})`
      : "#e5e7eb";
  return (
    <main className="wallet">
      <header className="encabezado">
        <div className="logo">VW</div>

        <div>
          <h1>Virtual Wallet</h1>
          <p>Tu dinero, bajo tu control</p>
        </div>
      </header>

      <section className="tarjeta-saldo">
        <p>Saldo disponible</p>

        <h2>
          {saldo === null ? "—" : pesos.format(saldo)}
        </h2>

        <span>Cuenta de demostración · COP</span>
      </section>

      <section className="panel bolsillo">
        <div className="bolsillo-cabecera">
          <div>
            <h2>Bolsillo de ahorro</h2>
            <p>Dinero apartado de tu saldo disponible</p>
          </div>
          <strong className="bolsillo-saldo">{ahorro === null ? "—" : pesos.format(ahorro)}</strong>
        </div>
        <form onSubmit={moverBolsillo}>
          <div className="bolsillo-acciones">
            <button type="button" aria-pressed={accionAhorro === "depositos"} disabled={enviando} onClick={() => { setAccionAhorro("depositos"); setMensajeBolsillo(""); }}>Apartar dinero</button>
            <button type="button" aria-pressed={accionAhorro === "retiros"} disabled={enviando} onClick={() => { setAccionAhorro("retiros"); setMensajeBolsillo(""); }}>Sacar dinero</button>
          </div>
          <label>
            Monto en COP
            <input type="number" min="0.01" step="0.01" required value={montoAhorro} onChange={(e) => setMontoAhorro(e.target.value)} disabled={enviando} placeholder="Ejemplo: 10000" />
          </label>
          <button type="submit" disabled={enviando || ahorro === null || saldo === null}>
            {enviando ? "Procesando..." : accionAhorro === "depositos" ? "Confirmar ahorro" : "Devolver al saldo"}
          </button>
        </form>
        {mensajeBolsillo && <p className="exito" role="status">{mensajeBolsillo}</p>}
        {errorBolsillo && <p className="error" role="alert">{errorBolsillo}</p>}
      </section>

      <div className="acciones">
        {(["ingresos", "retiros", "envios"] as Operacion[]).map(
          (op) => (
            <button
              key={op}
              type="button"
              className={operacion === op ? "activo" : ""}
              onClick={() => cambiarOperacion(op)}
              disabled={enviando}
            >
              {nombres[op]}
            </button>
          )
        )}
      </div>

      <section className="panel">
        <h2>{nombres[operacion]} dinero</h2>

        <form onSubmit={registrar}>
          <label>
            Monto en COP

            <input
              type="number"
              min="0.01"
              step="0.01"
              placeholder="Ejemplo: 20000"
              value={monto}
              onChange={(e) => setMonto(e.target.value)}
              disabled={enviando}
              required
            />
          </label>

          {operacion === "envios" ? (
            <>
              <label>
                Destinatario

                <select
                  value={destino}
                  onChange={(e) => setDestino(e.target.value)}
                  disabled={
                    cargandoCuentas ||
                    cuentas.length === 0 ||
                    enviando
                  }
                  required
                >
                  <option value="">
                    {cargandoCuentas
                      ? "Cargando destinatarios..."
                      : "Selecciona una cuenta"}
                  </option>

                  {cuentas.map((cuenta) => (
                    <option key={cuenta.id} value={cuenta.id}>
                      {cuenta.nombre} · {cuenta.id.slice(-8)}
                    </option>
                  ))}
                </select>
              </label>

              {errorCuentas && (
                <div>
                  <p className="error" role="alert">
                    {errorCuentas}
                  </p>

                  <button
                    type="button"
                    onClick={() => void cargarDestinatarios()}
                    disabled={cargandoCuentas || enviando}
                  >
                    Reintentar carga
                  </button>
                </div>
              )}

              {!cargandoCuentas &&
                !errorCuentas &&
                cuentas.length === 0 && (
                  <p>No hay otras cuentas disponibles para enviar dinero.</p>
                )}

              {cuentaSeleccionada && (
                <p>
                  Enviarás a: <strong>{cuentaSeleccionada.nombre}</strong>
                </p>
              )}
            </>
          ) : (
            <label>
              Descripción

              <input
                maxLength={200}
                placeholder="Descripción del movimiento"
                value={descripcion}
                onChange={(e) => setDescripcion(e.target.value)}
                disabled={enviando}
                required
              />
            </label>
          )}

          {operacion === "retiros" && (
            <label>
              Categoría

              <input
                maxLength={80}
                placeholder="Ejemplo: Alimentación"
                value={categoria}
                onChange={(e) => setCategoria(e.target.value)}
                disabled={enviando}
                required
              />
            </label>
          )}

          <button
            type="submit"
            disabled={
              enviando ||
              (operacion === "envios" && !cuentaSeleccionada)
            }
          >
            {enviando
              ? "Procesando..."
              : `Confirmar ${nombres[operacion].toLowerCase()}`}
          </button>
        </form>

        {mensaje && (
          <p className="exito" role="status">
            {mensaje}
          </p>
        )}

        {error && (
          <p className="error" role="alert">
            {error}
          </p>
        )}
      </section>
      <section className="panel">
        <h2>¿En qué gastas tu dinero?</h2>
        <p className="subtitulo-gastos">
          Distribución de tus gastos registrados por categoría
        </p>

        {totalGastos === 0 ? (
          <p className="sin-gastos">
            Todavía no tienes gastos registrados.
          </p>
        ) : (
          <div className="resumen-gastos">
            <div
              className="grafica-dona"
              style={{ background: fondoGrafica }}
              role="img"
              aria-label={`Distribución de gastos por categoría. Total: ${pesos.format(totalGastos)}`}
            >
              <div className="centro-dona">
                <span>Total gastado</span>
                <strong>{pesos.format(totalGastos)}</strong>
              </div>
            </div>

            <div className="leyenda-gastos">
              {gastos.map(([categoria, monto], indice) => (
                <div className="fila-gasto" key={categoria}>
                  <span
                    className="punto-color"
                    style={{
                      background: colores[indice % colores.length],
                    }}
                  />

                  <div className="detalle-gasto">
                    <strong>{categoria}</strong>
                    <span>{pesos.format(monto)}</span>
                  </div>

                  <strong className="porcentaje-gasto">
                    {((monto / totalGastos) * 100).toLocaleString(
                      "es-CO",
                      { maximumFractionDigits: 1 }
                    )}
                    %
                  </strong>
                </div>
              ))}
            </div>
          </div>
        )}
      </section>
      <section className="panel">
        <div className="titulo-historial">
          <h2>Historial de movimientos</h2>

          <button
            type="button"
            disabled={enviando}
            onClick={() => {
              setError("");
              actualizar().catch((e) => setError(e.message));
            }}
          >
            Actualizar
          </button>
        </div>

        {movimientos.length === 0 ? (
          <p>No hay movimientos cargados.</p>
        ) : (
          movimientos.map((m) => {
            const entrada =
              m.tipo === "Ingreso" ||
              m.tipo === "TransferenciaEntrada" ||
              m.tipo === "AhorroRetiro";

            return (
              <article className="movimiento" key={m.id}>
                <div>
                  <strong>{m.descripcion}</strong>

                  <p>
                    {m.tipo} · {m.categoria}
                  </p>

                  <small>
                    {new Date(m.fecha).toLocaleString("es-CO")}
                  </small>
                </div>

                <strong className={entrada ? "entrada" : "salida"}>
                  {entrada ? "+" : "-"}
                  {pesos.format(m.monto)}
                </strong>
              </article>
            );
          })
        )}
      </section>
    </main>
  );
}