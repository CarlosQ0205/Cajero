using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CajeroAutomatico
{
    // Representa un usuario del cajero
    public class Usuario
    {
        public string Id { get; set; }
        public string Nombre { get; set; }
        public string Clave { get; set; }
        public decimal Saldo { get; set; }

        public Usuario(string id, string nombre, string clave, decimal saldo)
        {
            Id = id;
            Nombre = nombre;
            Clave = clave;
            Saldo = saldo;
        }
    }

    // Representa un movimiento (retiro, depósito, consulta, etc.)
    public class Movimiento
    {
        public DateTime Fecha { get; set; }
        public string Tipo { get; set; }
        public decimal Monto { get; set; }

        public Movimiento(string tipo, decimal monto)
        {
            Fecha = DateTime.Now;
            Tipo = tipo;
            Monto = monto;
        }

        public override string ToString()
        {
            return $"{Fecha} - {Tipo} - {Monto:C}";
        }
    }

    // Clase para manejar los archivos planos
    public class ArchivoManager
    {
        private string usuariosPath = "usuarios.txt";
        private string movimientosPath = "movimientos.txt";

        // Leer usuarios desde archivo
        public List<Usuario> LeerUsuarios()
        {
            var usuarios = new List<Usuario>();
            if (File.Exists(usuariosPath))
            {
                foreach (var linea in File.ReadAllLines(usuariosPath))
                {
                    if (!string.IsNullOrWhiteSpace(linea)) // Ignorar líneas vacías
                    {
                        var datos = linea.Split('|');
                        usuarios.Add(new Usuario(
                            datos[0].Trim(),                 // ID sin espacios
                            datos[1].Trim(),                 // Nombre sin espacios
                            datos[2].Trim(),                 // Clave sin espacios
                            decimal.Parse(datos[3].Trim())   // Saldo
                        ));
                    }
                }
            }
            return usuarios;
        }

        // Guardar usuarios en archivo
        public void GuardarUsuarios(List<Usuario> usuarios)
        {
            var lineas = usuarios.Select(u => $"{u.Id}|{u.Nombre}|{u.Clave}|{u.Saldo}");
            File.WriteAllLines(usuariosPath, lineas);
        }

        // Guardar movimiento
        public void GuardarMovimiento(string usuarioId, Movimiento mov)
        {
            File.AppendAllText(movimientosPath, $"{usuarioId}|{mov.Fecha}|{mov.Tipo}|{mov.Monto}\n");
        }

        // Leer últimos 5 movimientos de un usuario
        public List<string> LeerUltimosMovimientos(string usuarioId)
        {
            if (!File.Exists(movimientosPath)) return new List<string>();
            var lineas = File.ReadAllLines(movimientosPath)
                              .Where(l => l.StartsWith(usuarioId))
                              .Reverse()
                              .Take(5)
                              .ToList();
            return lineas;
        }
    }

    // Clase principal del Cajero Automático
    public class Cajero
    {
        private Usuario usuarioActual;
        private ArchivoManager archivo = new ArchivoManager();
        private List<Usuario> usuarios;

        public Cajero()
        {
            usuarios = archivo.LeerUsuarios();
        }

        // a. Inicio de Sesión
        public bool Login(string id, string clave)
        {
            usuarioActual = usuarios.FirstOrDefault(u => u.Id == id && u.Clave == clave);
            return usuarioActual != null;
        }
        // Método para exponer la lista de usuarios (solo para pruebas)
        public List<Usuario> GetUsuarios()
        {
            return usuarios;
        }
        // b. Depósito
        public void Depositar(decimal monto)
        {
            usuarioActual.Saldo += monto;
            archivo.GuardarUsuarios(usuarios);
            archivo.GuardarMovimiento(usuarioActual.Id, new Movimiento("Depósito", monto));
        }

        // c. Retiro
        public bool Retirar(decimal monto)
        {
            if (monto <= usuarioActual.Saldo)
            {
                usuarioActual.Saldo -= monto;
                archivo.GuardarUsuarios(usuarios);
                archivo.GuardarMovimiento(usuarioActual.Id, new Movimiento("Retiro", monto));
                return true;
            }
            return false;
        }

        // d. Consulta de Saldo
        public decimal ConsultarSaldo()
        {
            archivo.GuardarMovimiento(usuarioActual.Id, new Movimiento("Consulta de Saldo", 0));
            return usuarioActual.Saldo;
        }

        // e. Consulta últimos 5 movimientos
        public List<string> ConsultarMovimientos()
        {
            return archivo.LeerUltimosMovimientos(usuarioActual.Id);
        }

        // f. Cambio de Clave
        public void CambiarClave(string nuevaClave)
        {
            usuarioActual.Clave = nuevaClave;
            archivo.GuardarUsuarios(usuarios);
            archivo.GuardarMovimiento(usuarioActual.Id, new Movimiento("Cambio de Clave", 0));
        }
    }

    // Programa Principal con menú
    public class Program
    {
        static void Main(string[] args)
        {
            Cajero cajero = new Cajero();
                        
            // Aquí vuelve el login normal
            Console.WriteLine("=== Cajero Automático ===");
            Console.Write("ID de usuario: ");
            string id = Console.ReadLine();
            Console.Write("Clave: ");
            string clave = Console.ReadLine();

            if (!cajero.Login(id, clave))
            {
                Console.WriteLine("Inicio de sesión fallido.");
                return;
            }

            int opcion;
            do
            {
                Console.WriteLine("\n1. Depositar\n2. Retirar\n3. Consultar Saldo\n4. Últimos 5 Movimientos\n5. Cambiar Clave\n6. Salir");
                Console.Write("Seleccione una opción: ");
                opcion = int.Parse(Console.ReadLine());

                switch (opcion)
                {
                    case 1:
                        Console.Write("Monto a depositar: ");
                        decimal montoDep = decimal.Parse(Console.ReadLine());
                        cajero.Depositar(montoDep);
                        Console.WriteLine("Depósito realizado.");
                        break;
                    case 2:
                        Console.Write("Monto a retirar: ");
                        decimal montoRet = decimal.Parse(Console.ReadLine());
                        if (cajero.Retirar(montoRet))
                            Console.WriteLine("Retiro exitoso.");
                        else
                            Console.WriteLine("Fondos insuficientes.");
                        break;
                    case 3:
                        Console.WriteLine($"Saldo actual: {cajero.ConsultarSaldo():C}");
                        break;
                    case 4:
                        Console.WriteLine("Últimos 5 movimientos:");
                        foreach (var mov in cajero.ConsultarMovimientos())
                            Console.WriteLine(mov);
                        break;
                    case 5:
                        Console.Write("Nueva clave: ");
                        string nuevaClave = Console.ReadLine();
                        cajero.CambiarClave(nuevaClave);
                        Console.WriteLine("Clave cambiada exitosamente.");
                        break;
                }

            } while (opcion != 6);

            Console.WriteLine("Gracias por usar el cajero.");
        }
    }
}

