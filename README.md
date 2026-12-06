# Prueba de la Herramienta

La prueba de la herramienta se encuentra disponible en [Itch.io](https://elpatata2008.itch.io/markov-chains-hill-climbing)

# Hill Climbing

El contenido consiste de una grilla de 10x10 caracteres, donde cada celda puede ser:
- Muro (W)
- Suelo (F)
- Enemigo a distancia (R)
- Enemigo a cuerpo a cuerpo (M).

Además se pre-generan una entrada en la parte inferior y una salida en la parte superior. Una grilla es inválida cuando no hay conexión directa desde de la salida y entrada, es decir, que el camino no sea inaccesible.

## Mutación y Evaluación
Al generar un candidato, primero se empieza por el estado inicial. Luego, en cada iteración, hay un 50\% de mutación, donde puede cambiar un tile en una posición aleatoria por otro tile aleatorio, o intercambia 2 tiles de 2 posiciones aleatorias. Luego el vecino es evaluado para ver si es mejor que el estado actual, y si llega a serlo, el vecino pasa a ser el nuevo estado actual del candidato. Esto se repite con 5 candidatos para tener más resultados.

Todos los valores de la evaluación está normalizados, es decir, son sólo valores de 0,0 a 1,0. La evaluación tiene 3 pasos antes de entregar el resultado final:
    
- **Restricción**: Se busca la distancia de la entrada a la salida y todas las celdas alcanzables. Si la entrada y salida no está conectadas, este campo reduce su puntuación en 1/4.
- **Preferencia**: Se cuenta la cantidad de muros, enemigos a distancia, enemigos a cuerpo a cuerpo y el total de enemigos en la sala. Se evalúa la relación entre el máximo de enemigos con la diferencia entre la cantidad de enemigos y la cantidad de enemigos deseados, la proporción entre enemigos a distancia con enemigos a cuerpo a cuerpo y la densidad de los muros.
- **Calidad**: Se revisa cada celda y las 4 adyacentes (Norte, Sur, Este, Oeste), y se cuenta la cantidad de veces que se cumple: Muro con Muro, Enemigo a distancia con muro (Cobertura) y Enemigo a distancia con Enemigo a cuerpo a cuerpo. Luego se toma la relación entre la cantidad de muros, cantidad de enemigos a distancia y cantidad de enemigos total respectivamente.
    
Con los 3 campos evaluados, se calcula el promedio ponderado de la Preferencia sumada la Calidad, para después ser multiplicada por la Restricción. Como la Restricción no elimina al vecino actual, evita que se eliminen ramas completas de vecinos, ya que un vecino puede pasar de válido a inválido a la siguiente iteración.

## Control del Usuario
Con clic izquierdo se puede bloquear o desbloquear celdas en el estado actual de la búsqueda. De esta forma, se puede pseudo-controlar la mutación al momento de mutar un vecino. Las celdas donde están la entrada y salida no se pueden desbloquear y quedarán en ese lugar hasta que se genere un estado aleatorio nuevo.

Hay una ventana donde se pueden cambiar los pesos para algunos aspectos. Estos pesos sólo pueden ser de 0.0 a 1.0, y multiplican su aspecto correspondiente, ajustando así que tan importante es dicho valor al momento de buscar. Dependiendo de la combinación de pesos, estos pueden llegar a tener menor o mayor prioridad en la búsqueda.
Las metas actúan como valores de referencia para el algoritmo y tienen un máximo, pero no garantizan resultados específicos en los candidatos, sino ayudan al algoritmo a buscar por ahí. 

> El máximo no funciona como un límite obligatorio y sólo se usa para calcular el puntaje.


- **Meta de Enemigos** (Enemy Goal): Ayuda al algoritmo que tan cerca está de la cantidad de enemigos que desea el usuario. 20 enemigos como máximo.
- **Meta de Proporción** (Ranged Ratio Goal): Ayuda al algoritmo a que trate de mantener una proporción entre los enemigos, es decir, en 0.5 el algoritmo buscará candidatos donde haya una proporción de enemigos a distancia y cuerpo a cuerpo de 1:1.
- **Meta de Muros** (Wall Goal): Al igual que la meta de enemigos, pero con muros. 25 muros como máximo.
- **Peso de enemigos** (Enemy Weight): Qué tanto importa la cantidad de enemigos.
- **Peso de Proporción** (Ration Weight): Qué tanto importa la proporción de enemigos a distancia con cuerpo a cuerpo.
- **Peso de muros** (Wall Weight): Qué tanto importan la densidad de los muros.
- **Peso de Agrupación de los muros** (Cluster Weight): Qué tanto importa que los muros estén pegados y no separados.
- **Peso de Cobertura** (Cover Weight): Qué tanto importa que los enemigos a distancia estén apegados a un muro, simulando cobertura.
- **Peso de Dispersión** (Spread Weight): Qué tanto importa que los enemigos estén separados.

El usuario puede cambiar el número de iteraciones al momento de buscar vecinos para cada candidato. Además, cómo se generan 5 candidatos, el usuario puede seleccionar uno de ellos y reemplazar al estado actual con ese, haciendo que la búsqueda continúe por ahí. Así permite al usuario a buscar por caminos específicos o buscar variaciones de un candidato que le gustó. Además, existe un botón para poder terminar la búsqueda y evitar hacer algún cambio extra.
Existe un botón que permite generar un estado aleatorio (Random Init State), pero este sólo asigna tiles mediante probabilidad: 70\% para Piso, 20\% para muro, 5\% para enemigo a distancia y 5\% para enemigos a cuerpo a cuerpo. Este no considera evaluación, por lo que las metas y pesos no afectarán a este nuevo estado aleatorio.

# Cadenas de Markov
El contenido consiste en una grilla de Nx12 caracteres, donde cada celda puede ser:
- Pasto (G)
- Metal (M)
- Plataforma (P)
- Espina (S)
- Aire (-).

El tile de Aire se usa para evitar errores en la representación, ya que al ser una grilla de caracteres, no pueden haber caracteres nulos (null), porque al momento de ser traducidos para construirse en un Tilemap, esto puede provocar errores en la construcción. N equivale al número de columnas deseadas al generar el mapa, esta puede variar de 1 a INFINITO, y la altura de cada columna es de 12 caracteres, haciendo que cada columna equivalga a un texto de 12 caracteres.

## Aprendizaje y Generación
Se extraen las columnas de la(s) muestra(s) con un orden N. Luego se guarda las probabilidades de cada columna basado en cuántos patrones tiene una columna antes. Por ejemplo, las transiciones de la columna D puede ser ABC o BAC, entonces el algoritmo aprender que después de esos patrones de columnas, hay una probabilidad de que la siguiente columna sea la D, y si otra columna, por ejemplo la E, comparte estas mismas transiciones, se reajusta las probabilidad para que las siguiente columna sea la D o la E.
El problema que esto puede provocar es que si se usa un orden bajo, como 1-3, podría generar poca coherencia en los patrones del mapa, o hasta converger en un patrón específico, repitiéndolo continuamente hasta llegar al tamaño deseado. Por lo que, dependiendo del tamaño y variedad de las muestras, es mejor usar un orden mayor, como 6.

## Control del Usuario
Con clic izquierdo, el usuario puede colocar un tile que desee en la grilla. La grilla tiene un tamaño de 30x12 celdas, dando suficiente espacio creativo, pero limitando la generación exclusivamente a un nivel horizontal. Con clic derecho se puede eliminar celdas colocadas en la muestra.
Existe un botón para poder limpiar la muestra actual en caso de que al usuario no le esté gustando, evitando que tenga que eliminar cada tile colocada manualmente. Además también puede eliminar todas las muestras añadidas en caso de que el algoritmo no esté generando algo coherente. Esto último sucede cuando se añaden muestras MUY variadas o aleatorias, ya que hace que el algoritmo no pueda encontrar patrones válidos y que a veces recurra a vacío total en cada columna, por lo que es recomendable usar el ancho completo de la creación de muestras para que el algoritmo funcione correctamente.

Además, existen 2 parámetros que el usuario puede editar a preferencia:

- **Orden**: Controla cuántas columnas se revisan hacia atrás al momento de crear las transiciones. Afecta el cómo el algoritmo aprender de las muestras.
- **Tamaño** (Target Length): Define que tan largo el usuario quiere que sea el resultado generado.

Cómo los resultados pueden ser enormes (dependiendo de lo que quiera el usuario), existe la posibilidad de moverse a través del resultado usando las teclas A y D (Iizquierda y Derecha Respectivamente), y puede cambiar la velocidad del movimiento en la barra inferior, no puede ser 0 o menor. O también puede arrastrar usando el Mouse + Clic Derecho para moverse.
