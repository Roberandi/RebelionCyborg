using System.Collections.Generic;
using UnityEngine;

public class ObjectPooler : MonoBehaviour
{
    // Usaremos un Singleton para acceder fácilmente desde el ControladorJugador
    public static ObjectPooler Instance;

    [System.Serializable]
    public class Pool
    {
        public string tag;
        public GameObject prefab;
        public int size;
    }

    [Header("Configuración de Pools")]
    public List<Pool> pools;

    // Diccionario para acceder a las listas de proyectiles por su Tag
    private Dictionary<string, Queue<GameObject>> poolDictionary;

    void Awake()
    {
        // 1. Implementación del Singleton
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject); // Asegura que solo haya una instancia
            return;
        }

        // 2. Inicialización de los Pools
        poolDictionary = new Dictionary<string, Queue<GameObject>>();

        foreach (Pool pool in pools)
        {
            Queue<GameObject> objectPool = new Queue<GameObject>();

            for (int i = 0; i < pool.size; i++)
            {
                // Instancia los objetos y los desactiva inmediatamente
                GameObject obj = Instantiate(pool.prefab, transform);
                obj.SetActive(false);
                objectPool.Enqueue(obj);
            }

            poolDictionary.Add(pool.tag, objectPool);
        }
    }

    /// <summary>
    /// Método público para obtener un objeto listo para usarse.
    /// </summary>
    /// <param name="tag">Tag del pool (ej: "PlayerBullet").</param>
    /// <param name="position">Posición de inicio del proyectil.</param>
    /// <param name="rotation">Rotación de inicio del proyectil.</param>
    /// <returns>El GameObject del proyectil reciclado.</returns>
    /*public GameObject SpawnFromPool(string tag, Vector3 position, Quaternion rotation)
    {
        // Seguridad: Si el tag no existe, retorna nulo.
        if (!poolDictionary.ContainsKey(tag))
        {
            Debug.LogWarning("Pool con tag " + tag + " no existe.");
            return null;
        }

        // 1. Saca el objeto de la cola (desencolar)
        GameObject objectToSpawn = poolDictionary[tag].Dequeue();

        // 2. Lo configura y activa
        objectToSpawn.SetActive(true);
        objectToSpawn.transform.position = position;
        objectToSpawn.transform.rotation = rotation;
        objectToSpawn.transform.parent = null; // Lo saca del PoolManager

        // *OPCIONAL: Llama a cualquier script en el proyectil que necesite reiniciarse*
       // IPooledObject pooledObj = objectToSpawn.GetComponent<IPooledObject>();
      //  if (pooledObj != null)
       // {
         //   pooledObj.OnObjectSpawn();
       // }

        // 3. Lo vuelve a poner al final de la cola (para reciclar)
       // poolDictionary[tag].Enqueue(objectToSpawn);

       // return objectToSpawn;
    }*/
}